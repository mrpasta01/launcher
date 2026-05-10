using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

namespace MyLauncher
{   

    public partial class Form1 : Form
    {
        private FlowLayoutPanel flowLayoutPanel1;
        private Panel topPanel;
        private TextBox txtName, txtPath, txtCategory, txtSearch;
        private string filePath = "links.txt";

        private Image GetIcon(string path)
        {
            try
            {
                // Если это ссылка на сайт
                if (path.StartsWith("http")) return null;

                // Вытаскиваем иконку ассоциированную с файлом/папкой
                using (Icon icon = Icon.ExtractAssociatedIcon(path))
                {
                    return icon.ToBitmap();
                }
            }
            catch { return null; }
        }

        public Form1()
        {
            this.Text = "Ultimate Launcher";
            this.Size = new Size(750, 600);
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Сначала создаем интерфейс (тут создается flowLayoutPanel1)
            InitializeCustomComponents();

            LoadButtons();

            this.AllowDrop = true;
            this.DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            this.DragDrop += Form1_DragDrop;

            txtCategory.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnAdd_Click(null, null); };
            txtPath.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnAdd_Click(null, null); };
            txtName.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnAdd_Click(null, null); };
        }

        private void InitializeCustomComponents()
        {
            // Верхняя панель
            topPanel = new Panel { Dock = DockStyle.Top, Height = 130, BackColor = Color.FromArgb(28, 28, 28) };
            this.Controls.Add(topPanel);

            // Панель для кнопок
            flowLayoutPanel1 = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(15), AutoScroll = true };
            this.Controls.Add(flowLayoutPanel1);
            flowLayoutPanel1.BringToFront();

            // Поля ввода 
            txtName = CreateTextBox(20, 25, 140, "Название");
            txtPath = CreateTextBox(170, 25, 220, "Путь / Ссылка");
            txtCategory = CreateTextBox(400, 25, 120, "Категория");

            // Добавляем их на панель
            topPanel.Controls.Add(txtName);
            topPanel.Controls.Add(txtPath);
            topPanel.Controls.Add(txtCategory);

            // Кнопка ДОБАВИТЬ
            Button btnAdd = new Button
            {
                Text = "ДОБАВИТЬ",
                Location = new Point(530, 23),
                Width = 100,
                Height = 25,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White
            };
            btnAdd.Click += BtnAdd_Click;
            topPanel.Controls.Add(btnAdd);

            // Поиск
            Label lblSearch = new Label { Text = "Поиск:", ForeColor = Color.Gray, Location = new Point(20, 85), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(70, 82), Width = 200, BackColor = Color.FromArgb(63, 63, 70), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            txtSearch.TextChanged += (s, e) => FilterButtons();
            topPanel.Controls.Add(lblSearch);
            topPanel.Controls.Add(txtSearch);
        }

        private TextBox CreateTextBox(int x, int y, int w, string labelText)
        {
            // Добавим маленькую подпись над полем, так как PlaceholderText не работает
            Label lbl = new Label
            {
                Text = labelText,
                Location = new Point(x, y - 18), // Чуть выше текстбокса
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8),
                AutoSize = true
            };
            topPanel.Controls.Add(lbl);

            return new TextBox
            {
                Location = new Point(x, y),
                Width = w,
                BackColor = Color.FromArgb(63, 63, 70),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            // Получаем массив путей перетаскиваемых объектов
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

            if (files.Length > 0)
            {
                string path = files[0];
                txtPath.Text = path; // Устанавливаем путь

                // Извлекаем имя файла или папки
                string name = "";
                if (File.Exists(path))
                {
                    // Если это файл - берем имя без расширения (.exe, .txt и т.д.)
                    name = Path.GetFileNameWithoutExtension(path);
                }
                else if (Directory.Exists(path))
                {
                    // Если это папка - берем имя последней папки в пути
                    name = new DirectoryInfo(path).Name;
                }

                // Подставляем имя в текстовое поле
                txtName.Text = name;

                // Фокус на поле Категория, чтобы сразу можно было её вписать
                txtCategory.Focus();
            }
            
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtPath.Text)) return;
            string cat = string.IsNullOrWhiteSpace(txtCategory.Text) ? "Разное" : txtCategory.Text;
            // Формат: Название|Путь|Категория|Клики
            File.AppendAllLines(filePath, new[] { $"{txtName.Text}|{txtPath.Text}|{cat}|0" });
            LoadButtons();
        }

        private void LoadButtons()
        {
            // Проверка на null - страховка от вылета
            if (flowLayoutPanel1 == null) return;
            flowLayoutPanel1.Controls.Clear();
            if (!File.Exists(filePath)) return;

            // Читаем, парсим и сортируем по кликам (4)
            var data = File.ReadAllLines(filePath)
                .Select(l => l.Split('|'))
                .Where(p => p.Length >= 2)
                .Select(p => new {
                    Name = p[0],
                    Path = p[1],
                    Cat = p.Length >= 3 ? p[2] : "Разное",
                    Clicks = p.Length >= 4 ? int.Parse(p[3]) : 0,
                    Raw = string.Join("|", p)
                })
                .OrderByDescending(x => x.Clicks) // Сортировка по популярности
                .GroupBy(x => x.Cat);

            foreach (var group in data)
            {
                Label lbl = new Label { Text = group.Key.ToUpper(), ForeColor = Color.FromArgb(0, 122, 204), Font = new Font("Segoe UI", 9, FontStyle.Bold), Width = flowLayoutPanel1.Width - 50, Margin = new Padding(0, 15, 0, 5) };
                flowLayoutPanel1.Controls.Add(lbl);

                foreach (var item in group)
                {
                    Button btn = new Button
                    {
                        Text = $"  {item.Name}\n  ({item.Clicks})", // Добавили пробелы слева для текста
                        Width = 160, // Немного увеличим ширину
                        Height = 60,
                        Margin = new Padding(5),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.FromArgb(63, 63, 70),
                        ForeColor = Color.White,
                        Tag = item.Name.ToLower(),
                        TextImageRelation = TextImageRelation.ImageBeforeText, // Иконка СЛЕВА от текста
                        TextAlign = ContentAlignment.MiddleLeft,
                        ImageAlign = ContentAlignment.MiddleLeft
                    };

                    // Пробуем поставить иконку
                    Image img = GetIcon(item.Path);
                    if (img != null)
                    {
                        // Масштабируем иконку до 32x32
                        btn.Image = new Bitmap(img, new Size(32, 32));
                    }
                    // АНИМАЦИЯ (Эффект наведения)
                    btn.MouseEnter += (s, e) => { btn.BackColor = Color.FromArgb(80, 80, 80); btn.ForeColor = Color.SkyBlue; };
                    btn.MouseLeave += (s, e) => { btn.BackColor = Color.FromArgb(60, 60, 60); btn.ForeColor = Color.White; };

                    btn.Click += (s, e) => RegisterClick(item.Raw);
                    btn.MouseDown += (s, e) => { if (e.Button == MouseButtons.Right) DeleteItem(item.Raw); };

                    flowLayoutPanel1.Controls.Add(btn);
                }
            }
        }

        private void RegisterClick(string rawLine)
        {
            var lines = File.ReadAllLines(filePath).ToList();
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i] == rawLine)
                {
                    var parts = lines[i].Split('|');
                    int clicks = parts.Length >= 4 ? int.Parse(parts[3]) : 0;
                    lines[i] = $"{parts[0]}|{parts[1]}|{(parts.Length >= 3 ? parts[2] : "Разное")}|{clicks + 1}";

                    // Запуск
                    try { Process.Start(new ProcessStartInfo { FileName = parts[1], UseShellExecute = true }); } catch { }
                    break;
                }
            }
            File.WriteAllLines(filePath, lines);
            LoadButtons(); // Перерисовываем, чтобы кнопка "всплыла" выше
        }

        private void FilterButtons()
        {
            string search = txtSearch.Text.ToLower();
            foreach (Control c in flowLayoutPanel1.Controls)
            {
                if (c is Button b)
                {
                    b.Visible = b.Tag.ToString().Contains(search);
                }
            }
        }

        private void DeleteItem(string rawLine)
        {
            if (MessageBox.Show("Удалить?", "Удаление", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                var lines = File.ReadAllLines(filePath).Where(l => l != rawLine).ToArray();
                File.WriteAllLines(filePath, lines);
                LoadButtons();
            }
        }
    }
}