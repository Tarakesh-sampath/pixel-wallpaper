using System;
using System.Collections.Generic;
using System.IO;

namespace PixelDesk
{
    sealed class TodoItem { public string Text; public bool Done; }

    /// <summary>The to-do list, kept in a text file: "[ ] buy milk" or "[x] buy milk", one item per line.</summary>
    sealed class TodoList
    {
        public const int Most = 10, LongestText = 60;
        readonly string file;
        readonly Action<string> record;
        public readonly List<TodoItem> Items = new List<TodoItem>();

        /// <param name="file">Null keeps the list in memory only.</param>
        public TodoList(string file, Action<string> record)
        {
            this.file = file;
            this.record = record;
            if (file == null || !File.Exists(file)) return;
            foreach (string line in File.ReadAllLines(file))
                if (line.Length > 4 && line[0] == '[' && line[2] == ']') Items.Add(new TodoItem { Done = line[1] == 'x', Text = line.Substring(4) });
        }

        public int Open { get { int n = 0; foreach (TodoItem i in Items) if (!i.Done) n++; return n; } }

        public void Add(string text) { if (Items.Count < Most && text.Trim() != "") { Items.Add(new TodoItem { Text = text.Trim() }); Save(); } }
        public void Flip(TodoItem item) { item.Done = !item.Done; Save(); }
        public void Remove(TodoItem item) { Items.Remove(item); Save(); }

        /// <summary>Writes a new file first, so that a crash cannot leave half a list.</summary>
        void Save()
        {
            if (file == null) return;
            var lines = new List<string>();
            foreach (TodoItem i in Items) lines.Add((i.Done ? "[x] " : "[ ] ") + i.Text);
            try
            {
                File.WriteAllLines(file + ".new", lines);
                if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file);
            }
            catch (UnauthorizedAccessException) { record("to-do list not saved: no write access"); }
            catch (IOException e) { record("to-do list not saved: " + e.Message); }
        }
    }
}
