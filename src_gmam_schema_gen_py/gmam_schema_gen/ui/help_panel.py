# -*- coding: utf-8 -*-
"""非模态「字段参数说明」窗：列 + 枚举说明，不与表格联动。"""

from __future__ import annotations

import tkinter as tk
from tkinter import ttk
from typing import List, Optional, Tuple

from ..help_texts import HELP_TOPIC_ORDER
from ..i18n import I18n


class FieldHelpPanel(tk.Toplevel):
    """单例式非模态帮助；外部用 show_field_help 打开。

    不使用 transient：部分 Windows + Tk 下 transient 附属窗会变成无边框/难关。
    """

    def __init__(self, master, i18n: I18n):
        super().__init__(master)
        self.i18n = i18n
        self._topics: List[Tuple[str, str]] = list(HELP_TOPIC_ORDER)
        self._labels: List[str] = []

        # 普通顶层窗，保留系统标题栏与关闭钮
        self.resizable(True, True)
        self.geometry("720x520")
        self.minsize(560, 400)

        self.columnconfigure(0, weight=1)
        self.rowconfigure(1, weight=1)

        self.intro = tk.Label(self, justify=tk.LEFT, anchor="w", wraplength=680)
        self.intro.grid(row=0, column=0, sticky="ew", padx=10, pady=(10, 4))

        body = ttk.Panedwindow(self, orient=tk.HORIZONTAL)
        body.grid(row=1, column=0, sticky="nsew", padx=10, pady=4)

        left = ttk.Labelframe(body, padding=4)
        right = ttk.Labelframe(body, padding=4)
        body.add(left, weight=1)
        body.add(right, weight=3)

        self._left_frm = left
        self._right_frm = right

        self.listbox = tk.Listbox(left, exportselection=False, activestyle="dotbox")
        ys = ttk.Scrollbar(left, orient=tk.VERTICAL, command=self.listbox.yview)
        self.listbox.configure(yscrollcommand=ys.set)
        self.listbox.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        ys.pack(side=tk.RIGHT, fill=tk.Y)
        self.listbox.bind("<<ListboxSelect>>", self._on_select)

        self.detail = tk.Text(right, wrap=tk.WORD, height=20, state=tk.DISABLED)
        dys = ttk.Scrollbar(right, orient=tk.VERTICAL, command=self.detail.yview)
        self.detail.configure(yscrollcommand=dys.set)
        self.detail.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        dys.pack(side=tk.RIGHT, fill=tk.Y)

        btn_bar = ttk.Frame(self, padding=(10, 4, 10, 10))
        btn_bar.grid(row=2, column=0, sticky="e")
        self.btn_close = ttk.Button(btn_bar, command=self._on_close)
        self.btn_close.pack(side=tk.RIGHT)

        self.protocol("WM_DELETE_WINDOW", self._on_close)
        self.apply_i18n()
        if self._topics:
            self.listbox.selection_set(0)
            self._show_topic(0)

    def apply_i18n(self):
        i = self.i18n
        self.title(i.help("window.title"))
        self.intro.configure(text=i.help("intro"))
        self._left_frm.configure(text=i.help("list.title"))
        self._right_frm.configure(text=i.help("body.title"))
        self.btn_close.configure(text=i.help("btn.close"))

        sel = self.listbox.curselection()
        idx = int(sel[0]) if sel else 0
        self.listbox.delete(0, tk.END)
        self._labels = []
        for kind, key in self._topics:
            if kind == "col":
                prefix = i.help("section.col")
                label = f"{prefix} {key}"
            else:
                prefix = i.help("section.enum")
                label = f"{prefix} {key}"
            self._labels.append(label)
            self.listbox.insert(tk.END, label)
        if self._topics:
            idx = min(idx, len(self._topics) - 1)
            self.listbox.selection_clear(0, tk.END)
            self.listbox.selection_set(idx)
            self.listbox.see(idx)
            self._show_topic(idx)

    def _on_select(self, _e=None):
        sel = self.listbox.curselection()
        if not sel:
            return
        self._show_topic(int(sel[0]))

    def _show_topic(self, index: int):
        if index < 0 or index >= len(self._topics):
            return
        kind, key = self._topics[index]
        help_key = f"col.{key}" if kind == "col" else f"enum.{key}"
        text = self.i18n.help(help_key)
        self.detail.configure(state=tk.NORMAL)
        self.detail.delete("1.0", tk.END)
        title = self._labels[index] if index < len(self._labels) else key
        self.detail.insert("1.0", f"{title}\n\n{text}")
        self.detail.configure(state=tk.DISABLED)

    def _on_close(self):
        global _panel
        _panel = None
        self.destroy()


_panel: Optional[FieldHelpPanel] = None


def show_field_help(master, i18n: I18n) -> FieldHelpPanel:
    """打开或唤起非模态说明窗。"""
    global _panel
    if _panel is not None:
        try:
            if _panel.winfo_exists():
                _panel.i18n = i18n
                _panel.apply_i18n()
                _panel.deiconify()
                _panel.lift()
                _panel.focus_force()
                return _panel
        except tk.TclError:
            _panel = None
    _panel = FieldHelpPanel(master, i18n)
    return _panel


def refresh_field_help_i18n(i18n: I18n) -> None:
    """语言切换时刷新已打开的说明窗。"""
    global _panel
    if _panel is None:
        return
    try:
        if _panel.winfo_exists():
            _panel.i18n = i18n
            _panel.apply_i18n()
    except tk.TclError:
        _panel = None
