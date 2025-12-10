using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace IssueTrackingWinForms
{
    // ---------- МОДЕЛИ ----------
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string CardNumber { get; set; } = "";
    }

    public class Item
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public string InventoryNumber { get; set; } = "";
        public bool IsAvailable { get; set; } = true;
    }

    public class IssueOperation
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ItemId { get; set; }
        public DateTime OperationDate { get; set; }
        public string OperationType { get; set; } = "";  // "Issue" / "Return"
        public DateTime? DueDate { get; set; }
        public string Comment { get; set; } = "";
    }

    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Isbn { get; set; } = "";
        public int Year { get; set; }
        public int AuthorId { get; set; }      // ссылка на Author
    }

    public class Author
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }


    // ---------- ГЛАВНАЯ ФОРМА ----------
    public partial class MainForm : Form
    {
        private Label lblCurrentUser;

        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;

        private List<Author> authors = new List<Author>();
        private int nextAuthorId = 1;

        // Каталог
        private List<Book> books = new List<Book>();
        private int nextBookId = 1;

        private DataGridView dgvBooks;
        private TextBox txtBookId;
        private TextBox txtBookTitle;
        private TextBox txtBookAuthor;
        private TextBox txtBookIsbn;
        private TextBox txtBookYear;
        private Button btnBookCreate;
        private Button btnBookUpdate;
        private Button btnBookDelete;
        private TextBox txtBookSearch;
        private ComboBox cbBookSearchField;
        private Button btnBookSearch;


        // "БД" в памяти
        private readonly AuthUser currentUser;
        private readonly List<User> users = new List<User>();
        private readonly List<Item> items = new List<Item>();
        private readonly List<IssueOperation> operations = new List<IssueOperation>();
        private int nextOpId = 1;

        // TabControl
        private TabControl tabControl;

        // Вкладка 1: выдача/возврат
        private ComboBox cbUsers;
        private ComboBox cbItems;
        private DateTimePicker dtpDueDate;
        private Button btnExtend;
        private Button btnIssue;
        private Button btnReturn;

        // Вкладка 2: проверка доступности
        private TextBox txtSearchInventory;
        private Button btnCheckAvailability;
        private Label lblAvailabilityResult;

        // Вкладка 3: история пользователя
        private TextBox txtUserCardHistory;
        private Button btnShowHistory;
        private DataGridView dgvHistory;

        public MainForm(AuthUser user)
        {
            currentUser = user;
            InitializeComponentCustom();
            InitData();
            InitTabs();
            BindCombos();
            ApplyAuthorization();
        }

        // вместо авто-сгенерированного InitializeComponent
        private void InitializeComponentCustom()
        {
            this.Text = "Учет выдач";
            this.Width = 900;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterScreen;

            // TabControl
            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.Top = 10;
            tabControl.Height = 520;
            this.Controls.Add(tabControl);

            // Статусная строка внизу
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel();
            statusStrip.Items.Add(statusLabel);
            statusStrip.Dock = DockStyle.Bottom;
            this.Controls.Add(statusStrip);

            // Текст со сведениями о пользователе и токене
            string tokenText = currentUser.SessionToken != Guid.Empty
                ? currentUser.SessionToken.ToString()
                : "нет токена";

            statusLabel.Text = "Пользователь: " + currentUser.Login +
                               " (" + currentUser.Role + "), токен: " + tokenText;
        }


        // ---------- начальные данные ----------
        private void InitData()
        {
            // авторы
            authors.Add(new Author { Id = nextAuthorId++, Name = "Автор А" });
            authors.Add(new Author { Id = nextAuthorId++, Name = "Автор Б" });

            // книги каталога
            books.Add(new Book { Id = nextBookId++, Title = "Книга каталога 1", AuthorId = 1, Isbn = "1001", Year = 2020 });
            books.Add(new Book { Id = nextBookId++, Title = "Книга каталога 2", AuthorId = 2, Isbn = "1002", Year = 2021 });

            // экземпляры, связанные с книгами
            items.Add(new Item { Id = 1, BookId = 1, Title = "Экз. 1", InventoryNumber = "B001", IsAvailable = true });
            items.Add(new Item { Id = 2, BookId = 1, Title = "Экз. 2", InventoryNumber = "B002", IsAvailable = true });
            items.Add(new Item { Id = 3, BookId = 2, Title = "Экз. 3", InventoryNumber = "B003", IsAvailable = true });

            users.Add(new User { Id = 1, FullName = "Иванов Иван", CardNumber = "U001" });
            users.Add(new User { Id = 2, FullName = "Петров Петр", CardNumber = "U002" });
        }

        // ---------- вкладки ----------
        private void InitTabs()
        {
            InitTabCatalog();
            InitTabIssueReturn();
            InitTabAvailability();
            InitTabHistory();

            // Ограничения по ролям
            if (currentUser.Role == UserRole.Reader)
            {
                // Читатель не может выдавать и принимать
                btnIssue.Enabled = false;
                btnReturn.Enabled = false;
            }
        }

        // ===== ВКЛАДКА 0: КАТАЛОГ =====
        private void InitTabCatalog()
        {
            TabPage page = new TabPage("Каталог");

            // Таблица книг
            dgvBooks = new DataGridView
            {
                Left = 10,
                Top = 10,
                Width = 550,
                Height = 250,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            dgvBooks.SelectionChanged += DgvBooks_SelectionChanged;
            page.Controls.Add(dgvBooks);

            // Правая панель ввода книги
            int baseLeftLabel = 580;
            int baseLeftText = 650;

            txtBookId = new TextBox { Left = baseLeftText, Top = 30, Width = 180, ReadOnly = true };
            txtBookTitle = new TextBox { Left = baseLeftText, Top = 70, Width = 180 };
            txtBookAuthor = new TextBox { Left = baseLeftText, Top = 110, Width = 180 };
            txtBookIsbn = new TextBox { Left = baseLeftText, Top = 150, Width = 180 };
            txtBookYear = new TextBox { Left = baseLeftText, Top = 190, Width = 180 };

            page.Controls.Add(new Label { Left = baseLeftLabel, Top = 33, Width = 60, Text = "ID" });
            page.Controls.Add(txtBookId);
            page.Controls.Add(new Label { Left = baseLeftLabel, Top = 73, Width = 60, Text = "Название" });
            page.Controls.Add(txtBookTitle);
            page.Controls.Add(new Label { Left = baseLeftLabel, Top = 113, Width = 60, Text = "Автор" });
            page.Controls.Add(txtBookAuthor);
            page.Controls.Add(new Label { Left = baseLeftLabel, Top = 153, Width = 60, Text = "ISBN" });
            page.Controls.Add(txtBookIsbn);
            page.Controls.Add(new Label { Left = baseLeftLabel, Top = 193, Width = 60, Text = "Год" });
            page.Controls.Add(txtBookYear);

            // Кнопки под полями
            btnBookCreate = new Button { Left = baseLeftLabel, Top = 230, Width = 80, Text = "Создать" };
            btnBookUpdate = new Button { Left = baseLeftLabel + 90, Top = 230, Width = 80, Text = "Изменить" };
            btnBookDelete = new Button { Left = baseLeftLabel + 180, Top = 230, Width = 80, Text = "Удалить" };

            btnBookCreate.Click += BtnBookCreate_Click;
            btnBookUpdate.Click += BtnBookUpdate_Click;
            btnBookDelete.Click += BtnBookDelete_Click;

            page.Controls.Add(btnBookCreate);
            page.Controls.Add(btnBookUpdate);
            page.Controls.Add(btnBookDelete);


            // Поиск
            cbBookSearchField = new ComboBox { Left = 10, Top = 270, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cbBookSearchField.Items.AddRange(new object[] { "ID", "Автор", "Название", "ISBN" });
            cbBookSearchField.SelectedIndex = 0;

            txtBookSearch = new TextBox { Left = 140, Top = 270, Width = 200 };
            btnBookSearch = new Button { Left = 350, Top = 268, Width = 80, Text = "Поиск" };
            btnBookSearch.Click += BtnBookSearch_Click;

            page.Controls.Add(cbBookSearchField);
            page.Controls.Add(txtBookSearch);
            page.Controls.Add(btnBookSearch);

            tabControl.TabPages.Add(page);

            BindBooksGrid(null); // первичное заполнение
        }

        private void BindBooksGrid(IEnumerable<Book> source)
        {
            List<Book> baseList = (source ?? books).ToList();

            var data = (from b in baseList
                        join a in authors on b.AuthorId equals a.Id
                        select new
                        {
                            b.Id,
                            b.Title,
                            Author = a.Name,
                            b.Isbn,
                            b.Year
                        }).ToList();

            dgvBooks.DataSource = data;
        }

        private void DgvBooks_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvBooks.CurrentRow == null) return;
            object rowObj = dgvBooks.CurrentRow.DataBoundItem;
            if (rowObj == null) return;

            // динамическое приведение к анонимному типу
            dynamic d = rowObj;

            txtBookId.Text = d.Id.ToString();
            txtBookTitle.Text = d.Title;
            txtBookAuthor.Text = d.Author;
            txtBookIsbn.Text = d.Isbn;
            txtBookYear.Text = d.Year.ToString();
        }

        private int GetOrCreateAuthorId(string name)
        {
            name = name.Trim();
            if (string.IsNullOrEmpty(name))
                return 0;

            Author a = authors.FirstOrDefault(x => x.Name == name);
            if (a != null) return a.Id;

            a = new Author { Id = nextAuthorId++, Name = name };
            authors.Add(a);
            return a.Id;
        }


        private void BtnBookCreate_Click(object sender, EventArgs e)
        {
            int year;
            if (!int.TryParse(txtBookYear.Text, out year))
            {
                MessageBox.Show("Некорректный год.");
                return;
            }

            int authorId = GetOrCreateAuthorId(txtBookAuthor.Text);

            Book b = new Book
            {
                Id = nextBookId++,
                Title = txtBookTitle.Text,
                AuthorId = authorId,
                Isbn = txtBookIsbn.Text,
                Year = year
            };

            books.Add(b);
            BindBooksGrid(null);
        }

        private void BtnBookUpdate_Click(object sender, EventArgs e)
        {
            int id;
            int year;
            if (!int.TryParse(txtBookId.Text, out id))
            {
                MessageBox.Show("Сначала выберите книгу.");
                return;
            }
            if (!int.TryParse(txtBookYear.Text, out year))
            {
                MessageBox.Show("Некорректный год.");
                return;
            }

            Book b = books.FirstOrDefault(x => x.Id == id);
            if (b == null) return;

            int authorId = GetOrCreateAuthorId(txtBookAuthor.Text);

            b.Title = txtBookTitle.Text;
            b.AuthorId = authorId;
            b.Isbn = txtBookIsbn.Text;
            b.Year = year;

            BindBooksGrid(null);
        }

        private void BtnBookDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(txtBookId.Text, out id))
            {
                MessageBox.Show("Сначала выберите книгу.");
                return;
            }

            Book b = books.FirstOrDefault(x => x.Id == id);
            if (b == null) return;

            books.Remove(b);
            BindBooksGrid(null);
            txtBookId.Text = "";
            txtBookTitle.Text = "";
            txtBookAuthor.Text = "";
            txtBookIsbn.Text = "";
            txtBookYear.Text = "";
        }

        private void BtnBookSearch_Click(object sender, EventArgs e)
        {
            string text = txtBookSearch.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                BindBooksGrid(null);
                return;
            }

            IEnumerable<Book> result = books;
            string field = cbBookSearchField.SelectedItem.ToString();

            if (field == "ID")
            {
                int id;
                if (int.TryParse(text, out id))
                    result = books.Where(b => b.Id == id);
                else
                    result = new List<Book>();
            }
            else if (field == "Автор")
            {
                // сначала находим id авторов по имени, потом книги с этими AuthorId
                var authorIds = authors
                    .Where(a => a.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(a => a.Id)
                    .ToList();

                result = books.Where(b => authorIds.Contains(b.AuthorId));
            }
            else if (field == "Название")
            {
                result = books.Where(b =>
                    b.Title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            else if (field == "ISBN")
            {
                result = books.Where(b =>
                    b.Isbn.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            BindBooksGrid(result);
        }



        // ===== ВКЛАДКА 1: ВЫДАЧА / ВОЗВРАТ =====
        private void InitTabIssueReturn()
        {
            TabPage page = new TabPage("Выдача / возврат");

            cbUsers = new ComboBox { Left = 20, Top = 20, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            cbItems = new ComboBox { Left = 20, Top = 60, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            dtpDueDate = new DateTimePicker { Left = 20, Top = 100, Width = 200 };

            btnIssue = new Button { Left = 20, Top = 140, Width = 120, Text = "Выдать" };
            btnReturn = new Button { Left = 150, Top = 140, Width = 120, Text = "Принять возврат" };
            btnExtend = new Button { Left = 280, Top = 140, Width = 120, Text = "Продлить" };  // новая кнопка

            btnIssue.Click += BtnIssue_Click;
            btnReturn.Click += BtnReturn_Click;
            btnExtend.Click += BtnExtend_Click;   // обработчик продления

            page.Controls.Add(new Label { Left = 290, Top = 24, Text = "Пользователь" });
            page.Controls.Add(new Label { Left = 290, Top = 64, Text = "Экземпляр" });
            page.Controls.Add(new Label { Left = 290, Top = 104, Text = "Срок возврата" });

            page.Controls.Add(cbUsers);
            page.Controls.Add(cbItems);
            page.Controls.Add(dtpDueDate);
            page.Controls.Add(btnIssue);
            page.Controls.Add(btnReturn);
            page.Controls.Add(btnExtend);          // добавить на вкладку

            tabControl.TabPages.Add(page);
        }


        private void BindCombos()
        {
            cbUsers.DataSource = users.ToList();
            cbUsers.DisplayMember = "FullName";
            cbUsers.ValueMember = "Id";

            cbItems.DataSource = items.ToList();
            cbItems.DisplayMember = "Title";
            cbItems.ValueMember = "Id";
        }

        private void ApplyAuthorization()
        {
            // пример: читатель не может выдавать/принимать и менять каталог
            if (currentUser.Role == UserRole.Reader)
            {
                btnIssue.Enabled = false;
                btnReturn.Enabled = false;
                btnExtend.Enabled = false;

                // запрет CRUD каталога
                btnBookCreate.Enabled = false;
                btnBookUpdate.Enabled = false;
                btnBookDelete.Enabled = false;
            }

            // пример: библиотекарь не может удалять книги
            if (currentUser.Role == UserRole.Librarian)
            {
                btnBookDelete.Enabled = false;
            }
        }


        private void BtnExtend_Click(object sender, EventArgs e)
        {
            if (cbItems.SelectedItem == null)
            {
                MessageBox.Show("Выберите экземпляр.");
                return;
            }

            int itemId = (int)cbItems.SelectedValue;
            Item item = items.First(i => i.Id == itemId);

            if (item.IsAvailable)
            {
                MessageBox.Show("Экземпляр сейчас не выдан, продлевать нечего.");
                return;
            }

            // последняя выдача
            IssueOperation lastIssue = operations
                .Where(o => o.ItemId == itemId && o.OperationType == "Issue")
                .OrderByDescending(o => o.OperationDate)
                .FirstOrDefault();

            if (lastIssue == null)
            {
                MessageBox.Show("Не найдена активная выдача для продления.");
                return;
            }

            // простое правило: +7 дней от текущей даты
            DateTime newDue = DateTime.Now.AddDays(7);
            lastIssue.DueDate = newDue;

            MessageBox.Show("Срок возврата продлён до " + newDue.ToShortDateString() + ".");
        }


        private void BtnIssue_Click(object sender, EventArgs e)
        {
            if (cbUsers.SelectedItem == null || cbItems.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя и экземпляр.");
                return;
            }

            int userId = (int)cbUsers.SelectedValue;
            int itemId = (int)cbItems.SelectedValue;
            Item item = items.First(i => i.Id == itemId);

            if (!item.IsAvailable)
            {
                MessageBox.Show("Экземпляр уже выдан.");
                return;
            }

            item.IsAvailable = false;

            operations.Add(new IssueOperation
            {
                Id = nextOpId++,
                UserId = userId,
                ItemId = itemId,
                OperationDate = DateTime.Now,
                OperationType = "Issue",
                DueDate = dtpDueDate.Value,
                Comment = ""
            });

            MessageBox.Show("Выдача зарегистрирована.");
        }

        private void BtnReturn_Click(object sender, EventArgs e)
        {
            if (cbItems.SelectedItem == null)
            {
                MessageBox.Show("Выберите экземпляр.");
                return;
            }

            int itemId = (int)cbItems.SelectedValue;
            Item item = items.First(i => i.Id == itemId);

            if (item.IsAvailable)
            {
                MessageBox.Show("Экземпляр уже в наличии.");
                return;
            }

            IssueOperation lastIssue = operations
                .Where(o => o.ItemId == itemId && o.OperationType == "Issue")
                .OrderByDescending(o => o.OperationDate)
                .FirstOrDefault();

            if (lastIssue == null)
            {
                MessageBox.Show("Не найдена выдача для этого экземпляра.");
                return;
            }

            item.IsAvailable = true;

            operations.Add(new IssueOperation
            {
                Id = nextOpId++,
                UserId = lastIssue.UserId,
                ItemId = itemId,
                OperationDate = DateTime.Now,
                OperationType = "Return",
                Comment = ""
            });

            MessageBox.Show("Возврат зарегистрирован.");
        }

        // ===== ВКЛАДКА 2: ПРОВЕРКА ДОСТУПНОСТИ =====
        private void InitTabAvailability()
        {
            TabPage page = new TabPage("Проверка доступности");

            txtSearchInventory = new TextBox { Left = 20, Top = 20, Width = 200 };
            btnCheckAvailability = new Button { Left = 230, Top = 18, Width = 100, Text = "Проверить" };
            lblAvailabilityResult = new Label { Left = 20, Top = 60, Width = 820, Height = 60 };

            btnCheckAvailability.Click += BtnCheckAvailability_Click;

            page.Controls.Add(new Label { Left = 20, Top = 0, Text = "Инвентарный номер" });
            page.Controls.Add(txtSearchInventory);
            page.Controls.Add(btnCheckAvailability);
            page.Controls.Add(lblAvailabilityResult);

            tabControl.TabPages.Add(page);
        }

        private void BtnCheckAvailability_Click(object sender, EventArgs e)
        {
            string inv = txtSearchInventory.Text.Trim();
            if (string.IsNullOrEmpty(inv))
            {
                MessageBox.Show("Введите инвентарный номер.");
                return;
            }

            Item item = items.FirstOrDefault(i => i.InventoryNumber == inv);
            if (item == null)
            {
                lblAvailabilityResult.Text = "Экземпляр не найден.";
                return;
            }

            Book book = books.FirstOrDefault(b => b.Id == item.BookId);
            string bookTitle = book != null ? book.Title : "(неизвестная книга)";

            string status = item.IsAvailable ? "доступен" : "выдан";

            IssueOperation lastOp = operations
                .Where(o => o.ItemId == item.Id)
                .OrderByDescending(o => o.OperationDate)
                .FirstOrDefault();

            string extra = "";
            if (lastOp != null)
            {
                User user = users.FirstOrDefault(u => u.Id == lastOp.UserId);
                string userName = user != null ? user.FullName : "неизвестный пользователь";
                extra = " Последняя операция: " + lastOp.OperationType + " " +
                        lastOp.OperationDate.ToString("g") + ", пользователь: " + userName + ".";
            }

            lblAvailabilityResult.Text =
                "\"" + bookTitle + "\" (" + item.InventoryNumber + ") сейчас " + status + "." + extra;

        }

        // ===== ВКЛАДКА 3: ИСТОРИЯ ПОЛЬЗОВАТЕЛЯ =====
        private void InitTabHistory()
        {
            TabPage page = new TabPage("История пользователя");

            txtUserCardHistory = new TextBox { Left = 20, Top = 20, Width = 200 };
            btnShowHistory = new Button { Left = 230, Top = 18, Width = 120, Text = "Показать историю" };
            btnShowHistory.Click += BtnShowHistory_Click;

            dgvHistory = new DataGridView
            {
                Left = 20,
                Top = 60,
                Width = 820,
                Height = 400,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            page.Controls.Add(new Label { Left = 20, Top = 0, Text = "№ читательского билета" });
            page.Controls.Add(txtUserCardHistory);
            page.Controls.Add(btnShowHistory);
            page.Controls.Add(dgvHistory);

            tabControl.TabPages.Add(page);
        }

        private void BtnShowHistory_Click(object sender, EventArgs e)
        {
            string card = txtUserCardHistory.Text.Trim();
            if (string.IsNullOrEmpty(card))
            {
                MessageBox.Show("Введите номер читательского билета.");
                return;
            }

            User user = users.FirstOrDefault(u => u.CardNumber == card);
            if (user == null)
            {
                MessageBox.Show("Пользователь не найден.");
                return;
            }

            var history =
                from o in operations
                where o.UserId == user.Id
                orderby o.OperationDate descending
                join it in items on o.ItemId equals it.Id
                join b in books on it.BookId equals b.Id
                join a in authors on b.AuthorId equals a.Id
                select new
                {
                    Дата = o.OperationDate,
                    Операция = o.OperationType,
                    Книга = b.Title,
                    Автор = a.Name,
                    ИнвНомер = it.InventoryNumber,
                    СрокВозврата = o.DueDate,
                    Просрочено = (o.DueDate.HasValue && o.DueDate.Value < DateTime.Now && o.OperationType == "Issue") ? "Да" : "Нет",
                    Комментарий = o.Comment
            };

            dgvHistory.DataSource = history.ToList();
        }
    }
}
