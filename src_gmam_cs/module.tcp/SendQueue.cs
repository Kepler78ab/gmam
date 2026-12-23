using System.Collections.Generic;

namespace ModuleTcp
{
    public sealed class SendQueue
    {
        private readonly object _lock = new object();
        private readonly Queue<byte[]> _queue = new Queue<byte[]>();
        private int _maxSize;

        public SendQueue(int maxSize = 100)
        {
            _maxSize = maxSize > 0 ? maxSize : 1;
        }

        public void SetMaxSize(int maxSize)
        {
            lock (_lock)
                _maxSize = maxSize > 0 ? maxSize : 1;
        }

        public int MaxSize
        {
            get { lock (_lock) return _maxSize; }
        }

        public int Size
        {
            get { lock (_lock) return _queue.Count; }
        }

        public bool IsEmpty
        {
            get { lock (_lock) return _queue.Count == 0; }
        }

        public bool TryEnqueue(byte[] frame)
        {
            lock (_lock)
            {
                if (_queue.Count >= _maxSize)
                    return false;
                _queue.Enqueue(frame);
                return true;
            }
        }

        public bool TryEnqueueDropOldest(byte[] frame)
        {
            lock (_lock)
            {
                while (_queue.Count >= _maxSize && _queue.Count > 0)
                    _queue.Dequeue();
                _queue.Enqueue(frame);
                return true;
            }
        }

        public bool TryPeek(out byte[] frame)
        {
            lock (_lock)
            {
                if (_queue.Count == 0)
                {
                    frame = null;
                    return false;
                }
                frame = _queue.Peek();
                return true;
            }
        }

        public bool TryDequeue(out byte[] frame)
        {
            lock (_lock)
            {
                if (_queue.Count == 0)
                {
                    frame = null;
                    return false;
                }
                frame = _queue.Dequeue();
                return true;
            }
        }

        public void Clear()
        {
            lock (_lock)
                _queue.Clear();
        }
    }
}
