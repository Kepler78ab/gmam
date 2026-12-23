using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Gmam;
using ModuleTcp;

namespace ModuleTest
{
    /// <summary>
    /// 模块联调宿主：module.gmam + module.tcp。
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            int failed = 0;

            if (!RunHandwrittenCodecSmoke())
                failed++;
            if (!RunSchemaFileSmoke())
                failed++;
            if (!RunTcpRawEchoSmoke())
                failed++;
            if (!RunTcpGmamEnqueueSmoke())
                failed++;

            if (failed == 0)
            {
                Console.WriteLine("ALL PASSED");
                return 0;
            }
            Console.WriteLine("FAILED count=" + failed);
            return 1;
        }

        private static bool RunHandwrittenCodecSmoke()
        {
            Console.WriteLine("=== handwritten schema ===");
            var schema = new List<FieldDetail>
            {
                FieldStyle.MakeCharsField("id", 4),
                FieldStyle.MakeNumericField("n", 3, 0),
                FieldStyle.MakeReservedField("pad", 2)
            };
            var builder = new DataContentBuilder(schema);
            var values = new Dictionary<string, string>
            {
                { "id", "AB" },
                { "n", "7" }
            };
            var errors = new List<string>();
            byte[] data = builder.Build(values, errors);
            string expect = "AB  " + "007" + "  ";
            string got = Encoding.GetEncoding("ISO-8859-1").GetString(data);
            if (errors.Count > 0 || got != expect)
            {
                Console.WriteLine("FAIL handwritten: got=[" + got + "] expect=[" + expect + "]");
                foreach (var e in errors)
                    Console.WriteLine("  " + e);
                return false;
            }
            Console.WriteLine("OK handwritten len=" + data.Length + " hex=" + GmamError.ToHex(data));
            return true;
        }

        private static bool RunSchemaFileSmoke()
        {
            Console.WriteLine("=== schemas/smoke_data.gmam.json ===");
            Console.WriteLine("baseDir=" + SchemaLoader.ApplicationDir());

            IList<FieldDetail> schema;
            IList<string> loadErrors;
            if (!SchemaLoader.TryLoadDataSchemaFile("schemas/smoke_data.gmam.json", out schema, out loadErrors))
            {
                Console.WriteLine("FAIL load:");
                foreach (var e in loadErrors)
                    Console.WriteLine("  " + e);
                return false;
            }

            var builder = new DataContentBuilder(schema);
            var values = new Dictionary<string, string>
            {
                { "temp", "53.167" },
                { "volt", "12.35" },
                { "id", "z01" },
                { "note", "abcdef" },
                { "big", "12345" }
            };
            var errors = new List<string>();
            byte[] data = builder.Build(values, errors);
            string expect = "53167" + "0124" + "z01   " + "   " + "abcde" + "999";
            string got = Encoding.GetEncoding("ISO-8859-1").GetString(data);

            if (data.Length == 0 || errors.Count > 0 || got != expect)
            {
                Console.WriteLine("FAIL smoke build: got=[" + got + "] expect=[" + expect + "]");
                foreach (var e in errors)
                    Console.WriteLine("  " + e);
                return false;
            }

            Console.WriteLine("OK smoke len=" + data.Length + " data=[" + got + "]");
            return true;
        }

        private static bool RunTcpRawEchoSmoke()
        {
            Console.WriteLine("=== module.tcp Raw echo ===");
            TcpListener listener = null;
            GmamTcpClient client = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;

                var acceptDone = new ManualResetEvent(false);
                var gotFrame = new ManualResetEvent(false);
                byte[] echoed = null;
                Exception serverEx = null;

                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        using (TcpClient peer = listener.AcceptTcpClient())
                        using (NetworkStream ns = peer.GetStream())
                        {
                            acceptDone.Set();
                            var buf = new byte[256];
                            int n = ns.Read(buf, 0, buf.Length);
                            if (n > 0)
                            {
                                ns.Write(buf, 0, n);
                                ns.Flush();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        serverEx = ex;
                        acceptDone.Set();
                    }
                });

                client = new GmamTcpClient();
                var cfg = TcpClientConfig.Defaults();
                cfg.Host = "127.0.0.1";
                cfg.Port = port;
                cfg.AutoReconnect = false;
                cfg.FrameMode = TcpFrameMode.Raw;
                client.SetConfig(cfg);

                byte[] payload = Encoding.ASCII.GetBytes("ping-tcp");
                client.FrameReceived += f =>
                {
                    echoed = f;
                    gotFrame.Set();
                };
                string err = null;
                client.ErrorOccurred += m => { err = m; };

                client.ConnectToHost();
                if (!SpinWaitConnected(client, 3000))
                {
                    Console.WriteLine("FAIL tcp connect timeout err=" + err);
                    return false;
                }
                if (!acceptDone.WaitOne(3000))
                {
                    Console.WriteLine("FAIL server accept timeout");
                    return false;
                }
                if (serverEx != null)
                {
                    Console.WriteLine("FAIL server: " + serverEx.Message);
                    return false;
                }

                if (!client.Enqueue(payload))
                {
                    Console.WriteLine("FAIL enqueue");
                    return false;
                }
                if (!gotFrame.WaitOne(3000))
                {
                    Console.WriteLine("FAIL echo frame timeout err=" + err);
                    return false;
                }
                string got = Encoding.ASCII.GetString(echoed ?? new byte[0]);
                if (got != "ping-tcp")
                {
                    Console.WriteLine("FAIL echo mismatch got=" + got);
                    return false;
                }
                Console.WriteLine("OK tcp raw echo");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL tcp: " + ex);
                return false;
            }
            finally
            {
                if (client != null)
                    client.Dispose();
                if (listener != null)
                    listener.Stop();
            }
        }

        private static bool RunTcpGmamEnqueueSmoke()
        {
            Console.WriteLine("=== GMAM Build -> TCP Enqueue ===");
            TcpListener listener = null;
            GmamTcpClient client = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;

                var got = new ManualResetEvent(false);
                byte[] received = null;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    using (TcpClient peer = listener.AcceptTcpClient())
                    using (NetworkStream ns = peer.GetStream())
                    {
                        var buf = new byte[512];
                        int n = ns.Read(buf, 0, buf.Length);
                        if (n > 0)
                        {
                            received = new byte[n];
                            Buffer.BlockCopy(buf, 0, received, 0, n);
                        }
                        got.Set();
                    }
                });

                var schema = new List<FieldDetail>
                {
                    FieldStyle.MakeCharsField("msg", 8)
                };
                var builder = new DataContentBuilder(schema);
                var errors = new List<string>();
                byte[] frame = builder.Build(
                    new Dictionary<string, string> { { "msg", "HELLO" } }, errors);
                if (errors.Count > 0 || frame.Length != 8)
                {
                    Console.WriteLine("FAIL build for tcp");
                    return false;
                }

                client = new GmamTcpClient();
                var cfg = TcpClientConfig.Defaults();
                cfg.Host = "127.0.0.1";
                cfg.Port = port;
                cfg.AutoReconnect = false;
                client.SetConfig(cfg);
                client.ConnectToHost();
                if (!SpinWaitConnected(client, 3000))
                {
                    Console.WriteLine("FAIL gmam-tcp connect");
                    return false;
                }
                if (!client.Enqueue(frame))
                {
                    Console.WriteLine("FAIL gmam-tcp enqueue");
                    return false;
                }
                if (!got.WaitOne(3000))
                {
                    Console.WriteLine("FAIL gmam-tcp server read timeout");
                    return false;
                }
                string s = Encoding.GetEncoding("ISO-8859-1").GetString(received ?? new byte[0]);
                if (s != "HELLO   ")
                {
                    Console.WriteLine("FAIL gmam-tcp payload=[" + s + "]");
                    return false;
                }
                Console.WriteLine("OK gmam->tcp payload=[" + s + "]");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL gmam-tcp: " + ex.Message);
                return false;
            }
            finally
            {
                if (client != null)
                    client.Dispose();
                if (listener != null)
                    listener.Stop();
            }
        }

        private static bool SpinWaitConnected(GmamTcpClient client, int timeoutMs)
        {
            int start = Environment.TickCount;
            while (unchecked(Environment.TickCount - start) < timeoutMs)
            {
                if (client.IsConnected)
                    return true;
                Thread.Sleep(20);
            }
            return client.IsConnected;
        }
    }
}
