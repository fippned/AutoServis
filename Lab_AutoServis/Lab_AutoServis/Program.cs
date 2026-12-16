using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace AutoService
{
    internal class Program
    {
        const int Capacity = 100;        // скільки комірок виділено в кожному масиві

        static readonly DateTime MinDate = new DateTime(2000, 1, 1);   // найраніша допустима дата прийому

        // Сховище замовлень на паралельних масивах: по одному на кожне поле.
        // Замовлення номер i — це значення з індексом i в усіх масивах.
        // Вони лежать у полях класу, щоб не передавати вісім масивів у кожен метод.
        // Скільки комірок зайнято (count) і наступний номер (nextId) живуть у Main
        // і передаються через ref туди, де змінюються.
        static int[] ids = new int[Capacity];              // номер замовлення
        static string[] brands = new string[Capacity];     // марка авто
        static string[] plates = new string[Capacity];     // держномер
        static int[] workIds = new int[Capacity];          // код виду робіт (код із довідника, не назва)
        static DateTime[] dates = new DateTime[Capacity];  // дата прийому
        static double[] labor = new double[Capacity];      // вартість робіт
        static double[] parts = new double[Capacity];      // вартість запчастин
        static string[] statuses = new string[Capacity];   // статус

        // Довідник видів робіт — теж паралельні масиви: код, назва, ознака «активний».
        // Вид не видаляють, а вимикають, щоб старі записи не втратили назву виду.
        const int CatCapacity = 20;
        static int[] catIds = new int[CatCapacity];          // код виду робіт
        static string[] catNames = new string[CatCapacity];  // назва
        static bool[] catActive = new bool[CatCapacity];     // true — можна вибирати в нових записах
        static int catCount = 0;                             // скільки видів у довіднику
        static int nextCatId = 1;                            // код, який отримає наступний вид

        // Короткі назви місяців для шапки зведеної таблиці (індекс = номер місяця − 1)
        static readonly string[] MonthNames = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер", "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

        // Сутність «Користувач»: паралельні масиви під кожне поле, як і в довідника.
        // Відбиток пароля — число, самого пароля ніде немає.
        const int UserCapacity = 20;
        const string RoleAdmin = "адміністратор";
        const string RoleUser = "користувач";
        static int[] userIds = new int[UserCapacity];            // код користувача
        static string[] logins = new string[UserCapacity];       // логін (унікальний без урахування регістру)
        static int[] hashes = new int[UserCapacity];             // відбиток пароля
        static string[] fullNames = new string[UserCapacity];    // прізвище та ім'я
        static string[] roles = new string[UserCapacity];        // роль: адміністратор або користувач
        static bool[] userActive = new bool[UserCapacity];       // чи може входити
        static int userCount = 0;                                // скільки користувачів
        static int nextUserId = 1;                               // код наступного
        static int currentUser = -1;                             // індекс того, хто увійшов; -1 — ніхто

        // Назви файлів даних. Кожна сутність — окремий файл, один запис — один рядок,
        // поля розділені крапкою з комою (у наших даних її бути не може: назви проходять перевірку за змістом).
        const string RecordsFile = "records.txt";
        const string CategoriesFile = "categories.txt";
        const string UsersFile = "users.txt";

        // Ознака «є незбережені зміни»: її ставлять усі методи, що правлять дані, а збереження й завантаження скидають
        static bool unsaved = false;

        // CSV: роздільник винесено в константу — українські Excel і LibreOffice чекають «;», бо кома в них десяткова
        const string Separator = ";";
        const string CsvFile = "records.csv";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            int count = 0;   // скільки комірок зайнято
            int nextId = 1;  // номер, який отримає наступне замовлення

            PrintDataPaths();
            LoadEverything(ref count, ref nextId);   // автозавантаження при запуску: довідник, користувачі, записи

            EnsureFirstAdmin();   // порожнє сховище користувачів — створюємо першого адміністратора

            bool running = true;
            while (running)
            {
                // Доки ніхто не увійшов, доступний лише екран входу
                if (currentUser == -1)
                {
                    if (!StartScreen() && ConfirmExit(count))
                    {
                        running = false;
                    }
                    continue;
                }

                ShowMenu(count);
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowRequests(count); Pause(); break;
                    case "2": AddRequest(ref count, ref nextId); Pause(); break;
                    case "3": FindRequests(count); Pause(); break;
                    case "4": EditRequest(count); Pause(); break;
                    case "5": DeleteRequest(ref count); Pause(); break;
                    case "6": ShowPivot(count); Pause(); break;
                    case "7": MenuSave(count); Pause(); break;
                    case "8": MenuLoad(ref count, ref nextId); Pause(); break;
                    case "9": CsvMenu(ref count, ref nextId); Pause(); break;
                    case "10": ManageCategories(); Pause(); break;
                    case "11": FillSampleData(ref count, ref nextId); Pause(); break;
                    case "12": PrintSummary(count); Pause(); break;
                    case "13": ChangePassword(); Pause(); break;
                    case "14": CharExperiment(); Pause(); break;
                    case "15": Logout(); Pause(); break;
                    case "0": if (ConfirmExit(count)) { running = false; } break;
                    default: ShowUnknownChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню за роллю: користувач бачить перегляд, пошук і звіти,
        // адміністратор — усе. Це лише зручність: саму заборону перевіряють методи (RequireAdmin).
        static void ShowMenu(int count)
        {
            bool admin = IsAdmin();

            Console.WriteLine("=== Автосервіс ===");
            Console.WriteLine($"Користувач: {fullNames[currentUser]} ({roles[currentUser]})");
            Console.WriteLine($"Записів: {count} з {Capacity}");
            if (unsaved)
            {
                Console.WriteLine("Є незбережені зміни (пункт 7 — зберегти).");
            }
            Console.WriteLine("1 — показати всі записи");
            if (admin)
            {
                Console.WriteLine("2 — додати запис");
            }
            Console.WriteLine("3 — знайти за умовою");
            if (admin)
            {
                Console.WriteLine("4 — змінити запис");
                Console.WriteLine("5 — видалити запис");
            }
            Console.WriteLine("6 — зведена таблиця");
            if (admin)
            {
                Console.WriteLine("7 — зберегти у файл");
                Console.WriteLine("8 — завантажити з файлу");
                Console.WriteLine("9 — експорт та імпорт CSV");
                Console.WriteLine("10 — довідник видів робіт");
                Console.WriteLine("11 — заповнити тестовими даними");
            }
            Console.WriteLine("12 — підсумки");
            Console.WriteLine("13 — змінити пароль");
            Console.WriteLine("14 — дослід із кодами символів");
            Console.WriteLine("15 — вийти з облікового запису");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Повідомляє, що пункт ще не реалізовано
        static void ShowNotImplemented()
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            Console.WriteLine("Цей пункт поки не зроблено.");
        }

        // Повідомляє, що такого пункту меню немає
        static void ShowUnknownChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
        }

        // Виводить таблицю: символ, його код Unicode, скільки байтів займає в UTF-8,
        // і підсумок у символах та байтах. Один символ — не завжди один char: емодзі лежить
        // у рядку C# як два char (сурогатна пара), але це один символ з кодом понад 65535.
        static void ShowCharCodes(string text)
        {
            Console.WriteLine($"{"Символ",-9}{"Код",8}{"U+",8}{"Байтів",8}");

            int symbols = 0;
            int totalBytes = 0;
            int i = 0;

            while (i < text.Length)
            {
                string symbol;
                int code;

                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    symbol = text.Substring(i, 2);          // пара char — один символ
                    code = char.ConvertToUtf32(text, i);    // кодова позиція Unicode
                    i += 2;
                }
                else
                {
                    symbol = text.Substring(i, 1);
                    code = (int)text[i];                    // char — це і є число
                    i++;
                }

                // Байти рахуємо для цілого символу: окрема половина пари дала б хибний результат
                int bytes = Encoding.UTF8.GetByteCount(symbol);
                string shown = symbol == " " ? "(пробіл)" : symbol;

                Console.WriteLine($"{shown,-9}{code,8}{code.ToString("X4"),8}{bytes,8}");
                symbols++;
                totalBytes += bytes;
            }

            Console.WriteLine($"\nСимволів: {symbols}; елементів char (Length): {text.Length}; байтів у UTF-8: {totalBytes}.");
        }

        // Пункт меню 14: питає рядок і показує його коди та розмір
        static void CharExperiment()
        {
            string text = ReadText("Рядок для дослідження", 1, 40);
            ShowCharCodes(text);
        }

        // Відбиток пароля: число, пораховане з кодів символів. Множення на 31 робить результат
        // залежним від порядку символів, тому «ab» і «ba» дають різні відбитки.
        // unchecked: при переповненні int число «обертається» замість винятку — для відбитка це нормально.
        // Це навчальний принцип, а не справжній захист.
        static int PasswordHash(string password)
        {
            int hash = 7;

            for (int i = 0; i < password.Length; i++)
            {
                hash = unchecked(hash * 31 + (int)password[i]);
            }

            return hash;
        }

        // Читає пароль, не показуючи символів: на екрані зірочки.
        // Backspace стирає останній символ і його зірочку.
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);   // true — не друкувати натиснуту клавішу

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");   // крок назад, пробіл поверх зірочки, ще крок назад
                    }
                    continue;
                }

                if (char.IsControl(key.KeyChar))
                {
                    continue;   // Tab, Esc та інші службові клавіші в пароль не потрапляють
                }

                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Шукає користувача за логіном без урахування регістру. Повертає індекс або -1
        static int FindUserByLogin(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        // Додає користувача в масиви. Єдине місце, де заповнюються всі шість полів
        static void StoreUser(string login, string password, string fullName, string role)
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password);   // зберігаємо відбиток, не пароль
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;

            userCount++;
            nextUserId++;
            unsaved = true;
        }

        // Якщо користувачів немає — створює адміністратора з початковим паролем.
        // Без цього в порожній програмі неможливо було б увійти.
        static void EnsureFirstAdmin()
        {
            if (userCount > 0)
            {
                return;
            }

            StoreUser("admin", "admin1234", "Адміністратор", RoleAdmin);
            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin1234.");
            Console.WriteLine();
        }

        // Реєстрація: унікальний логін, пароль від чотирьох символів, роль завжди «користувач»
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadText("Логін", 3, 20);

            if (!OnlyLettersAndDigits(login))
            {
                Console.WriteLine("Логін може містити лише літери й цифри.");
                return false;
            }
            if (FindUserByLogin(login) != -1)
            {
                Console.WriteLine("Такий логін уже зайнятий.");
                return false;
            }

            string password = ReadPassword("Пароль: ");

            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий (щонайменше 4 символи).");
                return false;
            }

            string fullName = ReadName("Прізвище та ім'я", 2, 40);

            // Роль не запитуємо: інакше кожен зробив би себе адміністратором
            StoreUser(login, password, fullName, RoleUser);

            Console.WriteLine($"Користувача {login} створено.");
            return true;
        }

        // Вхід: повертає індекс користувача або -1. Одне повідомлення на обидві помилки,
        // щоб сторонній не міг дізнатися, які логіни існують.
        static int Login()
        {
            string login = ReadText("Логін", 1, 20);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            int index = FindUserByLogin(login);

            if (index != -1 && hashes[index] == hash && userActive[index])
            {
                return index;
            }

            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Екран до входу. Повертає false, якщо вибрано вихід з програми
        static bool StartScreen()
        {
            Console.WriteLine("=== Автосервіс: вхід ===");
            Console.WriteLine("1 — увійти");
            Console.WriteLine("2 — зареєструватися");
            Console.WriteLine("0 — вийти з програми");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    int index = Login();
                    if (index != -1)
                    {
                        currentUser = index;
                        Console.WriteLine($"Вітаємо, {fullNames[index]} ({roles[index]}).");
                    }
                    Pause();
                    return true;
                case "2":
                    Register();
                    Pause();
                    return true;
                case "0":
                    return false;
                default:
                    ShowUnknownChoice();
                    Pause();
                    return true;
            }
        }

        // Вихід з облікового запису: повертає програму на екран входу
        static void Logout()
        {
            currentUser = -1;
            Console.WriteLine("Ви вийшли з облікового запису.");
        }

        // Чи увійшов адміністратор
        static bool IsAdmin()
        {
            return currentUser != -1 && roles[currentUser] == RoleAdmin;
        }

        // Перевірка для дій, доступних будь-якому користувачу: потрібен лише вхід.
        // Повертає false (і пояснює), якщо ніхто не увійшов
        static bool RequireLogin()
        {
            if (currentUser == -1)
            {
                Console.WriteLine("Спершу увійдіть.");
                return false;
            }
            return true;
        }

        // Перевірка для дій адміністратора. Викликається на початку самої дії, тому
        // заборона діє, навіть якщо пункт меню приховано, але його номер набрано вручну.
        static bool RequireAdmin()
        {
            if (!RequireLogin())
            {
                return false;
            }
            if (!IsAdmin())
            {
                Console.WriteLine("Недостатньо прав: дія доступна лише адміністратору.");
                return false;
            }
            return true;
        }

        // Зміна пароля: поточний (звіряємо відбиток), потім двічі новий
        static void ChangePassword()
        {
            if (!RequireLogin())
            {
                return;
            }

            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }

            string first = ReadPassword("Новий пароль: ");
            if (first.Length < 4)
            {
                Console.WriteLine("Пароль закороткий (щонайменше 4 символи).");
                return;
            }

            string second = ReadPassword("Повторіть новий пароль: ");
            if (first != second)
            {
                Console.WriteLine("Паролі не збігаються, пароль не змінено.");
                return;
            }

            hashes[currentUser] = PasswordHash(first);
            unsaved = true;
            Console.WriteLine("Пароль змінено.");
        }

        // Повний шлях до файлу даних: у папці програми (bin\\Debug\\...), а не «поруч із кодом»
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);   // Combine сам ставить правильний роздільник
        }

        // Показує, куди підуть файли, щоб не шукати їх навмання
        static void PrintDataPaths()
        {
            Console.WriteLine("Файли даних:");
            Console.WriteLine("  " + PathTo(CategoriesFile));
            Console.WriteLine("  " + PathTo(UsersFile));
            Console.WriteLine("  " + PathTo(RecordsFile));
            Console.WriteLine();
        }

        // Записує масив рядків у файл. WriteAllLines мовчки затирає старий вміст — для «зберегти» це й потрібно.
        // Файл може бути зайнятий іншою програмою або папка — лише для читання: програма скаже про це й житиме далі.
        static bool WriteLinesSafe(string name, string[] lines)
        {
            try
            {
                File.WriteAllLines(PathTo(name), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено рядків: {lines.Length} ({name}).");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося зберегти {name}: {e.Message}");
                return false;
            }
        }

        // Читає всі рядки файлу. null — файлу немає або його не вдалося прочитати
        static string[] ReadLinesSafe(string name)
        {
            string path = PathTo(name);

            if (!File.Exists(path))
            {
                // Перший запуск — файлу ще немає, і це не помилка
                Console.WriteLine($"Файл {name} не знайдено, дані лишаються без змін (на першому запуску — порожнє сховище).");
                return null;
            }

            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати {name}: {e.Message}");
                return null;
            }
        }

        // Звіт про завантаження: скільки прийнято і скільки рядків було пошкоджено
        static void PrintLoaded(string name, int loaded, int skipped)
        {
            Console.WriteLine($"Завантажено: {loaded} ({name}).");
            if (skipped > 0)
            {
                Console.WriteLine($"Пропущено пошкоджених рядків: {skipped}.");
            }
        }

        // Зберігає записи: один рядок на запис. Масив рядків — розміром count, а не Capacity,
        // інакше у файл потрапила б сотня порожніх рядків.
        static bool SaveRecords(int count)
        {
            string[] lines = new string[count];

            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";" + brands[i] + ";" + plates[i] + ";" + workIds[i] + ";"
                         + dates[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + ";"      // дата — з явним форматом
                         + labor[i].ToString(CultureInfo.InvariantCulture) + ";"                   // дробове — з крапкою
                         + parts[i].ToString(CultureInfo.InvariantCulture) + ";"
                         + statuses[i];
            }

            return WriteLinesSafe(RecordsFile, lines);
        }

        // Завантажує записи. count обнуляємо перед циклом, інакше записи додалися б до наявних і подвоїлися.
        static bool LoadRecords(ref int count, ref int nextId)
        {
            string[] lines = ReadLinesSafe(RecordsFile);
            if (lines == null)
            {
                return false;
            }

            count = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;   // порожній рядок (зазвичай останній) — не запис
                }
                if (count == Capacity)
                {
                    Console.WriteLine("У файлі більше записів, ніж вміщає сховище; решту пропущено.");
                    break;
                }

                string[] fields = lines[i].Split(';');
                if (fields.Length != 8)
                {
                    skipped++;   // неповний або зайвий рядок
                    continue;
                }

                int id;
                int workId;
                DateTime date;
                double laborCost;
                double partsCost;

                // TryParse замість Parse: один зіпсований рядок не має обвалити завантаження решти
                if (!int.TryParse(fields[0], out id) || id < 1
                    || fields[1].Trim().Length == 0
                    || fields[2].Trim().Length == 0
                    || !int.TryParse(fields[3], out workId)
                    || CategoryIndex(workId) == -1   // код має бути в довіднику, тому довідник завантажуємо першим
                    || !DateTime.TryParseExact(fields[4], "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                    || !double.TryParse(fields[5], NumberStyles.Float, CultureInfo.InvariantCulture, out laborCost) || laborCost < 0
                    || !double.TryParse(fields[6], NumberStyles.Float, CultureInfo.InvariantCulture, out partsCost) || partsCost < 0
                    || !IsValidStatus(fields[7]))
                {
                    skipped++;
                    continue;
                }

                ids[count] = id;
                brands[count] = fields[1].Trim();
                plates[count] = fields[2].Trim();
                workIds[count] = workId;
                dates[count] = date;
                labor[count] = laborCost;
                parts[count] = partsCost;
                statuses[count] = fields[7];
                count++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextId = maxId + 1;   // нові записи продовжують нумерацію
            PrintLoaded(RecordsFile, count, skipped);
            return true;
        }

        // Довідник: id;назва;1/0 (активний). Назва без «;» — її перевіряє ReadName
        static bool SaveCategories()
        {
            string[] lines = new string[catCount];

            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + (catActive[i] ? "1" : "0");
            }

            return WriteLinesSafe(CategoriesFile, lines);
        }

        static bool LoadCategories()
        {
            string[] lines = ReadLinesSafe(CategoriesFile);
            if (lines == null)
            {
                return false;
            }

            catCount = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (catCount == CatCapacity)
                {
                    Console.WriteLine("У файлі більше видів, ніж вміщає довідник; решту пропущено.");
                    break;
                }

                string[] fields = lines[i].Split(';');
                int id;

                if (fields.Length != 3 || !int.TryParse(fields[0], out id) || id < 1
                    || fields[1].Trim().Length == 0
                    || (fields[2] != "0" && fields[2] != "1"))
                {
                    skipped++;
                    continue;
                }

                catIds[catCount] = id;
                catNames[catCount] = fields[1].Trim();
                catActive[catCount] = fields[2] == "1";
                catCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextCatId = maxId + 1;
            PrintLoaded(CategoriesFile, catCount, skipped);
            return true;
        }

        // Користувачі: id;логін;відбиток;прізвище та ім'я;роль;1/0. Зберігається відбиток, а не пароль
        static bool SaveUsers()
        {
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i].ToString(CultureInfo.InvariantCulture) + ";"
                         + fullNames[i] + ";" + roles[i] + ";" + (userActive[i] ? "1" : "0");
            }

            return WriteLinesSafe(UsersFile, lines);
        }

        static bool LoadUsers()
        {
            string[] lines = ReadLinesSafe(UsersFile);
            if (lines == null)
            {
                return false;
            }

            userCount = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (userCount == UserCapacity)
                {
                    Console.WriteLine("У файлі більше користувачів, ніж вміщає сховище; решту пропущено.");
                    break;
                }

                string[] fields = lines[i].Split(';');
                int id;
                int hash;

                if (fields.Length != 6 || !int.TryParse(fields[0], out id) || id < 1
                    || fields[1].Length == 0 || !OnlyLettersAndDigits(fields[1])
                    || !int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out hash)
                    || fields[3].Trim().Length == 0
                    || (fields[4] != RoleAdmin && fields[4] != RoleUser)
                    || (fields[5] != "0" && fields[5] != "1"))
                {
                    skipped++;
                    continue;
                }

                userIds[userCount] = id;
                logins[userCount] = fields[1];
                hashes[userCount] = hash;
                fullNames[userCount] = fields[3].Trim();
                roles[userCount] = fields[4];
                userActive[userCount] = fields[5] == "1";
                userCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextUserId = maxId + 1;
            PrintLoaded(UsersFile, userCount, skipped);
            return true;
        }

        // Зберігає все: довідник, користувачів, записи. Кожен файл зберігається незалежно,
        // тому збій одного не заважає решті; true — якщо вдалося все.
        static bool SaveEverything(int count)
        {
            bool ok = SaveCategories();
            ok = SaveUsers() && ok;       // && ok після виклику: SaveUsers виконується завжди
            ok = SaveRecords(count) && ok;
            if (ok)
            {
                unsaved = false;   // усе записано — незбережених змін немає
            }
            return ok;
        }

        // Завантажує все в правильному порядку: спершу довідник (записам потрібні його коди),
        // потім користувачі, потім записи. Той, хто увійшов, лишається в системі, якщо є у файлі.
        static void LoadEverything(ref int count, ref int nextId)
        {
            string who = currentUser == -1 ? null : logins[currentUser];

            LoadCategories();
            LoadUsers();
            LoadRecords(ref count, ref nextId);

            if (who != null)
            {
                currentUser = FindUserByLogin(who);   // індекси після завантаження могли змінитися
                if (currentUser != -1 && !userActive[currentUser])
                {
                    currentUser = -1;
                }
                if (currentUser == -1)
                {
                    Console.WriteLine("Вашого облікового запису в завантажених даних немає — потрібно увійти знову.");
                }
            }

            unsaved = false;   // у пам'яті те саме, що у файлах (адміністратор, якщо створений нижче, знову поставить ознаку)
            EnsureFirstAdmin();   // якщо користувачів не лишилось — програма створить адміністратора
        }

        // Пункт меню 7. Доступний лише адміністратору (перевірка в самому методі)
        static void MenuSave(int count)
        {
            if (!RequireAdmin())
            {
                return;
            }

            SaveEverything(count);
        }

        // Пункт меню 8. Доступний лише адміністратору
        static void MenuLoad(ref int count, ref int nextId)
        {
            if (!RequireAdmin())
            {
                return;
            }

            LoadEverything(ref count, ref nextId);
        }

        // Перед виходом: якщо після останнього збереження щось змінювалося — питає, чи зберегти.
        // Повертає true, якщо можна виходити
        static bool ConfirmExit(int count)
        {
            if (!unsaved)
            {
                return true;
            }

            if (Confirm("Є незбережені зміни. Зберегти перед виходом?"))
            {
                if (!SaveEverything(count))
                {
                    return Confirm("Не все вдалося зберегти. Вийти все одно?");
                }
            }

            return true;
        }

        // Готує значення для CSV: якщо в ньому є роздільник, лапки або перенесення рядка — бере в лапки.
        // Порядок важливий: спершу подвоюємо наявні лапки, і лише потім огортаємо все в лапки.
        static string Escape(string value)
        {
            if (value == null)
            {
                return "";
            }

            bool needQuotes = value.Contains(Separator)
                           || value.Contains("\"")
                           || value.Contains("\n")
                           || value.Contains("\r");

            if (!needQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // Експорт записів у CSV: заголовок, роздільник із константи, дата з явним форматом, дробові з крапкою.
        // Вид робіт виводимо назвою, а не кодом, щоб файл читався людиною в Excel.
        static void ExportCsv(int count)
        {
            string path = PathTo(CsvFile);
            string[] lines = new string[count + 1];   // +1 — рядок під заголовок

            lines[0] = string.Join(Separator, "Номер", "Марка", "Держномер", "Вид робіт", "Дата", "Роботи", "Запчастини", "Статус");

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(CultureInfo.InvariantCulture),
                    Escape(brands[i]),
                    Escape(plates[i]),
                    Escape(CategoryName(workIds[i])),
                    dates[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                    labor[i].ToString("F2", CultureInfo.InvariantCulture),
                    parts[i].ToString("F2", CultureInfo.InvariantCulture),
                    Escape(statuses[i]));
            }

            if (WriteCsvLines(path, lines))
            {
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
        }

        // Пункт 3 підменю: показує, що Escape робить із введеним текстом (перевірка на роздільнику й лапках)
        static void CheckEscape()
        {
            string text = ReadText("Текст для перевірки", 1, 40);
            Console.WriteLine($"Було:  {text}");
            Console.WriteLine($"Стало: {Escape(text)}");
        }

        // Перевіряє один рядок CSV. Повертає null, якщо рядок добрий, або причину відкидання.
        // Усі числа й дата — через TryParse: битий рядок у чужому файлі очікувана річ, а не виняток.
        static string ValidateCsvRow(string[] fields, out int id, out string brand, out string plate, out int workId,
                                     out DateTime date, out double laborCost, out double partsCost, out string status)
        {
            id = 0; brand = ""; plate = ""; workId = 0; date = DateTime.MinValue; laborCost = 0; partsCost = 0; status = "";

            if (fields.Length != 8)
            {
                return $"полів {fields.Length} замість 8";
            }
            if (!int.TryParse(fields[0].Trim(), out id) || id < 1)
            {
                return $"номер «{fields[0]}» не є додатним числом";
            }

            brand = Normalize(fields[1]);
            if (brand.Length < 2 || brand.Length > 50 || !LooksLikeName(brand))
            {
                return $"марка «{fields[1]}» не підходить";
            }

            plate = Normalize(fields[2]).ToUpper();
            if (plate.Length < 4 || plate.Length > 10 || !OnlyLettersAndDigits(plate))
            {
                return $"держномер «{fields[2]}» некоректний";
            }

            int kind = CategoryIndexByName(Normalize(fields[3]));
            if (kind == -1)
            {
                return $"виду робіт «{fields[3]}» немає в довіднику";
            }
            workId = catIds[kind];

            if (!DateTime.TryParseExact(fields[4].Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return $"дата «{fields[4]}» не існує або записана не як дд.мм.рррр";
            }
            if (date < MinDate || date > DateTime.Today)
            {
                return $"дата {fields[4]} поза допустимим діапазоном";
            }

            if (!double.TryParse(fields[5].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out laborCost) || laborCost < 0 || laborCost > 1000000)
            {
                return $"вартість робіт «{fields[5]}» не є числом від 0 до 1000000";
            }
            if (!double.TryParse(fields[6].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out partsCost) || partsCost < 0 || partsCost > 1000000)
            {
                return $"вартість запчастин «{fields[6]}» не є числом від 0 до 1000000";
            }

            status = Normalize(fields[7]).ToLower();
            if (!IsValidStatus(status))
            {
                return $"статус «{fields[7]}» невідомий";
            }

            return null;
        }

        // Друкує звіт про імпорт: скільки прочитано, прийнято, відкинуто, і кожен відкинутий рядок із причиною
        static void PrintImportReport(int read, int accepted, int rejected, int[] rejectLine, string[] rejectWhy)
        {
            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");

            for (int i = 0; i < rejected; i++)
            {
                Console.WriteLine($"  рядок {rejectLine[i]}: {rejectWhy[i]}");
            }
        }

        // Читає всі рядки CSV. Для кожної біди — окреме повідомлення; null означає «не вдалося».
        // Конкретні типи стоять перед загальним IOException, бо FileNotFoundException і
        // DirectoryNotFoundException — його нащадки; інакше вони б ніколи не спрацювали.
        static string[] ReadCsvLines(string path)
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Файл {Path.GetFileName(path)} не знайдено. Спершу виконайте експорт або покладіть файл у папку програми.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Папку {Path.GetDirectoryName(path)} не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання цього файлу.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати файл — можливо, він відкритий в іншій програмі: {e.Message}");
            }

            return null;
        }

        // Записує рядки CSV. true — якщо вдалося
        static bool WriteCsvLines(string path, string[] lines)
        {
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Папку {Path.GetDirectoryName(path)} не знайдено, файл не створено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис: папка або файл доступні лише для читання.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати файл: {e.Message}");
                Console.WriteLine("Можливо, він відкритий в Excel або іншій програмі.");
            }

            return false;
        }

        // Імпорт із CSV з вибором поведінки: додати до наявних або замінити все сховище.
        // Спершу файл розбирається у тимчасові масиви, і лише потім змінюється сховище, тому
        // помилка не руйнує наявні дані.
        static void ImportCsv(ref int count, ref int nextId)
        {
            int mode = ReadInt("Режим імпорту: 1 — додати до наявних, 2 — замінити все сховище", 1, 2);
            bool replace = mode == 2;

            if (replace && !Confirm($"Усі наявні записи ({count}) буде замінено. Продовжити?"))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            string[] lines = ReadCsvLines(PathTo(CsvFile));
            if (lines == null)
            {
                return;   // причину вже сказано
            }

            int read = 0;
            int accepted = 0;
            int rejected = 0;
            int[] rejectLine = new int[lines.Length];
            string[] rejectWhy = new string[lines.Length];

            // Тимчасові масиви під прийняті рядки (їх не більше, ніж рядків у файлі)
            int[] tIds = new int[lines.Length];
            string[] tBrands = new string[lines.Length];
            string[] tPlates = new string[lines.Length];
            int[] tWork = new int[lines.Length];
            DateTime[] tDates = new DateTime[lines.Length];
            double[] tLabor = new double[lines.Length];
            double[] tParts = new double[lines.Length];
            string[] tStatuses = new string[lines.Length];

            bool firstSeen = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                string[] fields = lines[i].Split(new string[] { Separator }, StringSplitOptions.None);

                if (!firstSeen)
                {
                    firstSeen = true;
                    int probe;
                    if (!int.TryParse(fields[0].Trim(), out probe))
                    {
                        continue;   // перше поле не число — це заголовок
                    }
                }

                read++;

                int id;
                string brand;
                string plate;
                int workId;
                DateTime date;
                double laborCost;
                double partsCost;
                string status;

                string why = ValidateCsvRow(fields, out id, out brand, out plate, out workId, out date, out laborCost, out partsCost, out status);

                // При заміні номери беруться з файлу, тому дублі всередині файлу неприпустимі
                if (why == null && replace && FindIndexById(tIds, accepted, id) != -1)
                {
                    why = $"номер {id} уже зустрічався у файлі";
                }

                if (why != null)
                {
                    rejectLine[rejected] = i + 1;
                    rejectWhy[rejected] = why;
                    rejected++;
                    continue;
                }

                tIds[accepted] = id;
                tBrands[accepted] = brand;
                tPlates[accepted] = plate;
                tWork[accepted] = workId;
                tDates[accepted] = date;
                tLabor[accepted] = laborCost;
                tParts[accepted] = partsCost;
                tStatuses[accepted] = status;
                accepted++;
            }

            PrintImportReport(read, accepted, rejected, rejectLine, rejectWhy);

            if (replace && accepted == 0)
            {
                Console.WriteLine("Жодного коректного запису: наявні дані не змінено.");
                return;
            }

            // Тепер змінюємо сховище
            if (replace)
            {
                count = 0;
            }

            int room = Capacity - count;                       // скільки ще влазить
            int take = accepted < room ? accepted : room;      // беремо стільки, скільки влазить
            int maxId = 0;

            for (int k = 0; k < take; k++)
            {
                ids[count] = replace ? tIds[k] : nextId + k;   // додавання — нові номери, заміна — номери з файлу
                brands[count] = tBrands[k];
                plates[count] = tPlates[k];
                workIds[count] = tWork[k];
                dates[count] = tDates[k];
                labor[count] = tLabor[k];
                parts[count] = tParts[k];
                statuses[count] = tStatuses[k];

                if (ids[count] > maxId)
                {
                    maxId = ids[count];
                }
                count++;
            }

            nextId = replace ? maxId + 1 : nextId + take;

            Console.WriteLine($"Додано до сховища: {take}");

            if (accepted > take)
            {
                Console.WriteLine($"Не поміщається у сховищі (ліміт {Capacity}): {accepted - take} — ці записи пропущено.");
            }

            unsaved = true;
        }

        // Пункт меню 9: підменю CSV. Лише для адміністратора (перевірка в самому методі)
        static void CsvMenu(ref int count, ref int nextId)
        {
            if (!RequireAdmin())
            {
                return;
            }

            bool back = false;
            while (!back)
            {
                Console.WriteLine("=== CSV ===");
                Console.WriteLine("1 — експорт у CSV");
                Console.WriteLine("2 — імпорт із CSV");
                Console.WriteLine("3 — перевірити Escape");
                Console.WriteLine("0 — назад");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ExportCsv(count); break;
                    case "2": ImportCsv(ref count, ref nextId); break;
                    case "3": CheckEscape(); break;
                    case "0": back = true; break;
                    default: ShowUnknownChoice(); break;
                }
                if (!back)
                {
                    Console.WriteLine();
                }
            }
        }

        // Пауза й очищення екрана після дії
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Додає замовлення: збирає всі поля з перевіркою, відмовляє при повному сховищі,
        // номер призначає сама. count і nextId — ref, бо метод їх змінює.
        static void AddRequest(ref int count, ref int nextId)
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }
            if (CountActive() == 0)
            {
                Console.WriteLine("Немає активних видів робіт. Спершу додайте вид у довіднику (пункт 10).");
                return;
            }

            // Спершу збираємо всі значення в локальні змінні...
            string brand = ReadName("Марка авто", 2, 50);
            string plate = ReadPlate("Держномер");
            Console.WriteLine("Доступні види робіт:");
            PrintCategories(true);
            int workId = ReadCategoryId("Код виду робіт");
            DateTime date = ReadDate("Дата прийому", MinDate, DateTime.Today);
            double laborCost = ReadDouble("Вартість робіт, грн", 0, 1000000);
            double partsCost = ReadDouble("Вартість запчастин, грн", 0, 1000000);
            string status = ReadStatus("Статус (прийнято / в роботі / виконано): ");

            // ...і лише потім записуємо в усі масиви під одним індексом count
            ids[count] = nextId;
            brands[count] = brand;
            plates[count] = plate;
            workIds[count] = workId;
            dates[count] = date;
            labor[count] = laborCost;
            parts[count] = partsCost;
            statuses[count] = status;

            count++;
            nextId++;
            unsaved = true;

            Console.WriteLine($"Додано замовлення №{ids[count - 1]}.");
        }

        // Шукає вид робіт за кодом. Повертає індекс або -1, якщо коду немає
        static int CategoryIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // Шукає вид робіт за назвою без урахування регістру. Повертає індекс або -1
        static int CategoryIndexByName(string name)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (string.Equals(catNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        // Назва виду за кодом (для таблиць). Невідомий код — знак питання
        static string CategoryName(int id)
        {
            int index = CategoryIndex(id);
            if (index == -1)
            {
                return "?";
            }
            return catNames[index];
        }

        // Скільки видів зараз активні
        static int CountActive()
        {
            int total = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    total++;
                }
            }
            return total;
        }

        // Виводить довідник. onlyActive = true — лише активні (для вибору), false — усі зі станом
        static void PrintCategories(bool onlyActive)
        {
            int shown = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (onlyActive && !catActive[i])
                {
                    continue;
                }
                if (shown == 0)
                {
                    Console.WriteLine($"{"Код",4}  {"Назва",-16}Стан");
                }
                string state = catActive[i] ? "активний" : "вимкнений";
                Console.WriteLine($"{catIds[i],4}  {Fit(catNames[i], 16)}{state}");
                shown++;
            }

            if (shown == 0)
            {
                Console.WriteLine("Довідник порожній.");
            }
        }

        // Додає вид робіт: назва має бути унікальною, нові види активні.
        static void AddCategory()
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadName("Назва виду робіт", 2, 30);

            if (CategoryIndexByName(name) != -1)
            {
                Console.WriteLine($"Вид «{name}» уже є в довіднику.");
                return;
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;
            unsaved = true;

            Console.WriteLine($"Додано вид робіт «{name}», код {catIds[catCount - 1]}.");
        }

        // Вимикає вид робіт: рядок лишається, але його не можна вибрати в нових записах
        static void DisableCategory()
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            PrintCategories(false);
            int id = ReadInt("Код виду для вимкнення", 1, CatCapacity);
            int index = CategoryIndex(id);

            if (index == -1)
            {
                Console.WriteLine($"Виду з кодом {id} немає.");
                return;
            }
            if (!catActive[index])
            {
                Console.WriteLine("Цей вид уже вимкнений.");
                return;
            }
            if (!Confirm($"Вимкнути «{catNames[index]}»?"))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            catActive[index] = false;
            unsaved = true;
            Console.WriteLine("Вид вимкнено. Старі записи його зберігають.");
        }

        // Підменю довідника
        static void ManageCategories()
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            bool back = false;
            while (!back)
            {
                Console.WriteLine("=== Довідник видів робіт ===");
                Console.WriteLine("1 — показати всі");
                Console.WriteLine("2 — додати вид");
                Console.WriteLine("3 — вимкнути вид");
                Console.WriteLine("0 — назад");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": PrintCategories(false); break;
                    case "2": AddCategory(); break;
                    case "3": DisableCategory(); break;
                    case "0": back = true; break;
                    default: ShowUnknownChoice(); break;
                }
                if (!back)
                {
                    Console.WriteLine();
                }
            }
        }

        // Просить код виду робіт, доки не буде введено код активного виду з довідника
        static int ReadCategoryId(string prompt)
        {
            while (true)
            {
                int id = ReadInt(prompt, 1, CatCapacity);
                int index = CategoryIndex(id);

                if (index == -1)
                {
                    Console.WriteLine("Такого коду немає в довіднику.");
                }
                else if (!catActive[index])
                {
                    Console.WriteLine("Цей вид вимкнений, оберіть активний.");
                }
                else
                {
                    return id;
                }
            }
        }

        // Те саме для редагування: порожній Enter лишає поточний вид (навіть якщо його вимкнено)
        static int EditCategoryId(string prompt, int current)
        {
            while (true)
            {
                Console.Write($"{prompt} [{CategoryName(current)}]: ");
                string line = Console.ReadLine().Trim();

                if (line == "")
                {
                    return current;
                }

                int id;
                if (!int.TryParse(line, out id))
                {
                    Console.WriteLine("Введіть ціле число.");
                    continue;
                }

                int index = CategoryIndex(id);
                if (index == -1)
                {
                    Console.WriteLine("Такого коду немає в довіднику.");
                }
                else if (!catActive[index])
                {
                    Console.WriteLine("Цей вид вимкнений, оберіть активний.");
                }
                else
                {
                    return id;
                }
            }
        }

        // Будує зведену таблицю: рядок — вид із довідника, стовпець — місяць року year.
        // Один метод для двох режимів: sumMode = false рахує кількість записів, true — суму
        // (роботи + запчастини). Нічого не виводить, лише повертає масив.
        static double[,] BuildGrid(int count, int year, bool sumMode)
        {
            double[,] grid = new double[catCount, 12];   // нулі — початкове значення комірок

            for (int i = 0; i < count; i++)
            {
                int row = CategoryIndex(workIds[i]);   // код виду → номер рядка
                int col = dates[i].Month - 1;          // місяці 1..12, а індекси 0..11

                if (dates[i].Year == year && row >= 0)
                {
                    if (sumMode)
                    {
                        grid[row, col] += labor[i] + parts[i];
                    }
                    else
                    {
                        grid[row, col] += 1;
                    }
                }
            }

            return grid;
        }

        // Друкує таблицю з підсумками: справа — сума рядка, внизу — сума стовпців,
        // у куті — загальна сума. Вимкнені види позначені зірочкою.
        static void PrintGrid(double[,] grid, bool sumMode, int year)
        {
            int rows = grid.GetLength(0);   // кількість видів
            int cols = grid.GetLength(1);   // 12 місяців

            string unit = sumMode ? "сума, грн" : "кількість записів";
            Console.WriteLine($"Зведена таблиця за {year} рік ({unit})");

            Console.Write($"{"Вид робіт",-13}");
            for (int c = 0; c < cols; c++)
            {
                Console.Write($"{MonthNames[c],8}");
            }
            Console.WriteLine($"{"Разом",9}");

            double[] colTotals = new double[cols];   // підсумки стовпців — поза циклами
            double grandTotal = 0;                   // загальна сума — теж

            for (int r = 0; r < rows; r++)
            {
                double rowTotal = 0;   // оголошено ВСЕРЕДИНІ зовнішнього циклу: для кожного рядка з нуля

                string mark = catActive[r] ? " " : "*";
                Console.Write($"{mark}{Fit(catNames[r], 12)}");

                for (int c = 0; c < cols; c++)
                {
                    Console.Write($"{grid[r, c],8:0.##}");
                    rowTotal += grid[r, c];
                    colTotals[c] += grid[r, c];
                }

                Console.WriteLine($"{rowTotal,9:0.##}");
                grandTotal += rowTotal;
            }

            Console.Write($" {"Разом",-12}");
            double colSum = 0;
            for (int c = 0; c < cols; c++)
            {
                Console.Write($"{colTotals[c],8:0.##}");
                colSum += colTotals[c];
            }
            Console.WriteLine($"{grandTotal,9:0.##}");

            // Перевірка: два способи підсумувати одну таблицю мають дати одне число
            bool ok = Math.Abs(grandTotal - colSum) < 0.005;
            string verdict = ok ? "збігається" : "НЕ ЗБІГАЄТЬСЯ";
            Console.WriteLine($"Перевірка: сума підсумків рядків = {grandTotal:0.##}, сума підсумків стовпців = {colSum:0.##} — {verdict}");
            Console.WriteLine("* — вид вимкнений у довіднику");
        }

        // Пункт меню 6: питає рік і режим, будує та друкує зведену таблицю
        static void ShowPivot(int count)
        {
            if (!RequireLogin())
            {
                return;
            }

            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній, зведену таблицю будувати нема з чого.");
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає, зведена таблиця порожня.");
                return;
            }

            int year = ReadInt("Рік", MinDate.Year, DateTime.Today.Year);
            int mode = ReadInt("Що рахувати: 1 — кількість записів, 2 — сума (роботи + запчастини)", 1, 2);

            double[,] grid = BuildGrid(count, year, mode == 2);
            PrintGrid(grid, mode == 2, year);
        }

        // Виводить шапку таблиці замовлень
        static void PrintTableHeader()
        {
            Console.WriteLine($"{"№",4} {"Марка",-13}{"Держномер",-11}{"Вид робіт",-16}{"Дата",11}{"Роботи",11}{"Запчастини",11} {"Статус",-10}");
        }

        // Виводить один рядок таблиці — замовлення з індексом i; довгі марка й вид обрізаються через Fit
        static void PrintRequestRow(int i)
        {
            Console.WriteLine($"{ids[i],4} {Fit(brands[i], 12)} {plates[i],-11}{Fit(CategoryName(workIds[i]), 15)} {dates[i],11:dd.MM.yyyy}{labor[i],11:F2}{parts[i],11:F2} {statuses[i],-10}");
        }

        // Виводить усі замовлення таблицею й кількість записів
        static void PrintRequests(int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintTableHeader();

            // Обходимо до count, а не до ids.Length
            for (int i = 0; i < count; i++)
            {
                PrintRequestRow(i);
            }

            Console.WriteLine($"\nЗаписів: {count}.");
        }

        // Якщо довідник порожній — додає шість видів робіт. Інакше нічого не робить
        static void FillSampleCategories()
        {
            if (catCount > 0)
            {
                return;
            }

            string[] names = { "Діагностика", "Двигун", "Гальма", "Підвіска", "Шиномонтаж", "Електрика" };
            for (int i = 0; i < names.Length; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = names[i];
                catActive[catCount] = true;
                catCount++;
                nextCatId++;
            }
        }

        // Заповнює сховище 7 готовими замовленнями без запитань (дати відраховуються від сьогодні).
        // Один запис навмисно давній — він не потрапляє в підсумок поточного місяця.
        static void FillSampleData(ref int count, ref int nextId)
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            string[] sampleBrands = { "Toyota", "Skoda", "Renault", "Volkswagen", "Honda", "Ford", "Opel" };
            string[] samplePlates = { "AA1234BB", "KA5678CK", "BC2041AH", "AE9090KM", "CE3377AA", "BH1100EO", "AM7410TT" };
            int[] sampleWorkIds = { 2, 3, 4, 5, 1, 3, 6 };
            int[] sampleDaysAgo = { 40, 24, 15, 9, 6, 3, 1 };
            double[] sampleLabor = { 450, 800, 1200, 3500, 300, 800, 900 };
            double[] sampleParts = { 800, 1500, 2350.5, 4200, 0, 950, 1100 };
            string[] sampleStatuses = { "виконано", "виконано", "виконано", "в роботі", "виконано", "в роботі", "прийнято" };

            if (count + sampleBrands.Length > Capacity)
            {
                Console.WriteLine("Недостатньо місця для тестових записів.");
                return;
            }

            FillSampleCategories();   // без довідника записам нікуди посилатися

            for (int i = 0; i < sampleBrands.Length; i++)
            {
                ids[count] = nextId;
                brands[count] = sampleBrands[i];
                plates[count] = samplePlates[i];
                workIds[count] = catIds[(sampleWorkIds[i] - 1) % catCount];   // код з довідника, а не число навмання
                dates[count] = DateTime.Today.AddDays(-sampleDaysAgo[i]);
                labor[count] = sampleLabor[i];
                parts[count] = sampleParts[i];
                statuses[count] = sampleStatuses[i];

                count++;
                nextId++;
            }
            unsaved = true;

            Console.WriteLine($"Додано тестових записів: {sampleBrands.Length}. Усього: {count}.");
        }

        // Рахує суму (роботи + запчастини) по замовленнях виду workId за вказаний місяць.
        // Нічого не виводить. Для порожнього сховища повертає 0 — ділення тут немає.
        static double CalculateMonthTotal(int[] workCodes, DateTime[] acceptDates, double[] laborCosts,
            double[] partsCosts, int count, int workId, int year, int month)
        {
            double total = 0;

            for (int i = 0; i < count; i++)
            {
                if (workCodes[i] == workId && acceptDates[i].Year == year && acceptDates[i].Month == month)
                {
                    total += laborCosts[i] + partsCosts[i];
                }
            }
            return total;
        }

        // Виводить суму по кожному виду робіт із довідника за поточний місяць і загальну суму
        static void PrintMonthTotals(int count)
        {
            DateTime today = DateTime.Today;
            double all = 0;

            Console.WriteLine($"Сума по видах робіт за {today:MM.yyyy} (роботи + запчастини):");
            for (int k = 0; k < catCount; k++)
            {
                double total = CalculateMonthTotal(workIds, dates, labor, parts, count, catIds[k], today.Year, today.Month);
                Console.WriteLine($"  {Fit(catNames[k], 15)}{total,12:F2} грн");
                all += total;
            }
            Console.WriteLine($"  {"разом",-15}{all,12:F2} грн");
        }

        // Виводить таблицю замовлень, а під нею — підсумок за місяць
        static void ShowRequests(int count)
        {
            if (!RequireLogin())
            {
                return;
            }

            PrintRequests(count);

            if (count > 0)
            {
                Console.WriteLine();
                PrintMonthTotals(count);
            }
        }

        // Повертає індекс замовлення з номером id або -1, якщо такого немає.
        // Індекс (а не сам запис) потрібен, щоб дістати будь-яке поле з будь-якого масиву.
        static int FindIndexById(int[] idList, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (idList[i] == id)
                {
                    return i;   // знайшли — виходимо одразу
                }
            }

            return -1;          // дійшли до кінця, нічого немає
        }

        // Меню пошуку: вибір умови й виклик відповідного методу
        static void FindRequests(int count)
        {
            if (!RequireLogin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int kind = ReadInt("Шукати: 1 — за частиною марки, 2 — за діапазоном вартості робіт, 3 — у всіх текстових полях", 1, 3);

            if (kind == 1)
            {
                SearchByBrand(count);
            }
            else if (kind == 2)
            {
                SearchByLabor(count);
            }
            else
            {
                SearchAnywhere(count);
            }
        }

        // Пошук за частиною марки без урахування регістру й зайвих пробілів: виводить усі збіги й їх кількість
        static void SearchByBrand(int count)
        {
            string query = ReadText("Частина марки авто", 1, 50);   // ReadText уже нормалізує запит
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (Matches(brands[i], query, false))
                {
                    if (found == 0)
                    {
                        PrintTableHeader();   // шапку друкуємо лише тоді, коли є що показувати
                    }
                    PrintRequestRow(i);
                    found++;
                }
            }

            PrintSearchResult(found);
        }

        // Пошук за діапазоном вартості робіт [low, high].
        // Верхня межа читається з мінімумом low, тому нижня не може бути більшою за верхню.
        static void SearchByLabor(int count)
        {
            double low = ReadDouble("Вартість робіт від, грн", 0, 1000000);
            double high = ReadDouble("Вартість робіт до, грн", low, 1000000);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (labor[i] >= low && labor[i] <= high)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintRequestRow(i);
                    found++;
                }
            }

            PrintSearchResult(found);
        }

        // Пошук одного запиту в усіх текстових полях: марка, держномер, вид робіт, статус.
        // Показує записи, де збіглося хоч одне поле, і під кожним — у яких саме полях.
        // Режим: 1 — де завгодно в значенні, 2 — лише з початку значення.
        static void SearchAnywhere(int count)
        {
            string query = ReadText("Запит", 1, 50);
            int mode = ReadInt("Режим: 1 — будь-де в значенні, 2 — лише з початку значення", 1, 2);
            bool fromStart = mode == 2;
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                string where = "";   // назви полів зі збігом, через кому

                if (Matches(brands[i], query, fromStart))
                {
                    where += "марка";
                }
                if (Matches(plates[i], query, fromStart))
                {
                    where += (where.Length > 0 ? ", " : "") + "держномер";
                }
                if (Matches(CategoryName(workIds[i]), query, fromStart))
                {
                    where += (where.Length > 0 ? ", " : "") + "вид робіт";
                }
                if (Matches(statuses[i], query, fromStart))
                {
                    where += (where.Length > 0 ? ", " : "") + "статус";
                }

                if (where.Length > 0)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintRequestRow(i);
                    Console.WriteLine($"      ↳ збіг у полі: {where}");
                    found++;
                }
            }

            PrintSearchResult(found);
        }

        // Виводить підсумок пошуку: скільки знайдено, або що нічого не знайшлося
        static void PrintSearchResult(int found)
        {
            if (found == 0)
            {
                Console.WriteLine("Нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено: {found}.");
            }
        }

        // Приводить введений текст до ладу: null → "", прибирає пробіли по краях
        // і стискає кілька пробілів підряд до одного. Рядок незмінний, тому повертаємо новий.
        static string Normalize(string input)
        {
            if (input == null)
            {
                return "";
            }

            string result = input.Trim();   // результат потрібно присвоїти, інакше він пропаде

            while (result.Contains("  "))   // за один прохід три пробіли стають двома, тому цикл
            {
                result = result.Replace("  ", " ");
            }

            return result;
        }

        // Перевіряє текст за змістом: лише літери, пробіли, дефіси й апострофи,
        // причому літер щонайменше дві. Цифри й службові символи не проходять.
        static bool LooksLikeName(string value)
        {
            int letters = 0;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];   // value[i] — це char, порівнюємо з одинарними лапками

                if (char.IsLetter(c))
                {
                    letters++;
                }
                else if (c != ' ' && c != '-' && c != '\'' && c != '’' && c != 'ʼ')
                {
                    return false;   // апостроф буває трьох видів, дефіс і пробіл дозволені окремо
                }
            }

            return letters >= 2;
        }

        // Читає назву (марка, вид робіт): нормалізує, перевіряє довжину й зміст
        static string ReadName(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                string value = ReadText(prompt, minLength, maxLength);

                if (LooksLikeName(value))
                {
                    return value;
                }
                Console.WriteLine("Помилка: дозволені літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
            }
        }

        // Змінює назву: порожній Enter лишає поточне значення; нове перевіряється так само, як при додаванні
        static string EditName(string prompt, string current, int minLength, int maxLength)
        {
            while (true)
            {
                string input = ReadOptional($"{prompt} [{current}] ({minLength}–{maxLength} символів)");

                if (input == null)
                {
                    return current;
                }
                if (input.Length < minLength || input.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: довжина має бути від {minLength} до {maxLength} символів.");
                }
                else if (!LooksLikeName(input))
                {
                    Console.WriteLine("Помилка: дозволені літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
                }
                else
                {
                    return input;
                }
            }
        }

        // Робить значення рівно width символів: коротке доповнює пробілами,
        // довге обрізає й ставить «…» (один символ) на останню позицію.
        static string Fit(string value, int width)
        {
            if (value.Length <= width)   // перевірка обов'язкова: Substring довшого за рядок кидає виняток
            {
                return value.PadRight(width);
            }

            return value.Substring(0, width - 1) + "…";
        }

        // Чи є query у значенні value без урахування регістру.
        // fromStart = false — де завгодно (IndexOf), true — лише з початку (StartsWith).
        static bool Matches(string value, string query, bool fromStart)
        {
            if (fromStart)
            {
                return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            }

            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Читає рядок для зміни поля. Порожній Enter означає «залишити як було» — повертає null.
        static string ReadOptional(string prompt)
        {
            Console.Write($"{prompt}: ");
            string text = Normalize(Console.ReadLine());

            return text.Length == 0 ? null : text;
        }

        // Змінює текстове поле: порожній Enter повертає поточне значення
        static string EditText(string prompt, string current, int minLength, int maxLength)
        {
            while (true)
            {
                string input = ReadOptional($"{prompt} [{current}] ({minLength}–{maxLength} символів)");

                if (input == null)
                {
                    return current;
                }
                if (input.Length >= minLength && input.Length <= maxLength)
                {
                    return input;
                }
                Console.WriteLine($"Помилка: довжина має бути від {minLength} до {maxLength} символів.");
            }
        }

        // Змінює держномер: порожній Enter повертає поточне значення
        static string EditPlate(string current)
        {
            while (true)
            {
                string input = ReadOptional($"Держномер [{current}] (4–10 літер і цифр)");

                if (input == null)
                {
                    return current;
                }

                input = input.ToUpper();
                if (input.Length >= 4 && input.Length <= 10 && OnlyLettersAndDigits(input))
                {
                    return input;
                }
                Console.WriteLine("Помилка: потрібно 4–10 літер і цифр, без пробілів.");
            }
        }

        // Змінює ціле поле: порожній Enter повертає поточне значення
        static int EditInt(string prompt, int current, int min, int max)
        {
            while (true)
            {
                string input = ReadOptional($"{prompt} [{current}] ({min}–{max})");

                if (input == null)
                {
                    return current;
                }

                int value;
                if (!int.TryParse(input, out value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Змінює дійсне поле: порожній Enter повертає поточне значення
        static double EditDouble(string prompt, double current, double min, double max)
        {
            while (true)
            {
                string input = ReadOptional($"{prompt} [{current:F2}] ({min:0.##}–{max:0.##})");

                if (input == null)
                {
                    return current;
                }

                double value;
                if (!TryParseDouble(input, out value))
                {
                    Console.WriteLine("Помилка: потрібно ввести число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min:0.##} до {max:0.##}.");
                    continue;
                }
                return value;
            }
        }

        // Змінює дату: порожній Enter повертає поточне значення
        static DateTime EditDate(string prompt, DateTime current, DateTime min, DateTime max)
        {
            while (true)
            {
                string input = ReadOptional($"{prompt} [{current:dd.MM.yyyy}] ({min:dd.MM.yyyy}–{max:dd.MM.yyyy})");

                if (input == null)
                {
                    return current;
                }

                DateTime value;
                if (!TryParseDate(input, out value))
                {
                    Console.WriteLine("Помилка: введіть дату у форматі дд.мм.рррр, наприклад 05.11.2026.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: дата має бути від {min:dd.MM.yyyy} до {max:dd.MM.yyyy}.");
                    continue;
                }
                return value;
            }
        }

        // Змінює статус: порожній Enter повертає поточне значення
        static string EditStatus(string current)
        {
            while (true)
            {
                string input = ReadOptional($"Статус [{current}] (прийнято / в роботі / виконано)");

                if (input == null)
                {
                    return current;
                }

                input = input.ToLower();
                if (IsValidStatus(input))
                {
                    return input;
                }
                Console.WriteLine("Помилка: допустимі статуси — прийнято, в роботі, виконано.");
            }
        }

        // Змінює замовлення за номером. Номер не редагується.
        static void EditRequest(int count)
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер замовлення", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Замовлення №{id} не знайдено.");
                return;
            }

            Console.WriteLine("Поточні значення — у квадратних дужках. Порожній Enter лишає поле без змін.");

            // Спершу збираємо нові значення в локальні змінні...
            string brand = EditName("Марка авто", brands[index], 2, 50);
            string plate = EditPlate(plates[index]);
            Console.WriteLine("Доступні види робіт:");
            PrintCategories(true);
            int workId = EditCategoryId("Код виду робіт", workIds[index]);
            DateTime date = EditDate("Дата прийому", dates[index], MinDate, DateTime.Today);
            double laborCost = EditDouble("Вартість робіт, грн", labor[index], 0, 1000000);
            double partsCost = EditDouble("Вартість запчастин, грн", parts[index], 0, 1000000);
            string status = EditStatus(statuses[index]);

            // ...і лише потім записуємо їх у масиви
            brands[index] = brand;
            plates[index] = plate;
            workIds[index] = workId;
            dates[index] = date;
            labor[index] = laborCost;
            parts[index] = partsCost;
            statuses[index] = status;

            unsaved = true;

            Console.WriteLine($"Замовлення №{id} змінено.");
        }

        // Питає підтвердження: true лише для відповіді «так»
        static bool Confirm(string question)
        {
            Console.Write($"{question} (так/ні): ");
            string text = Console.ReadLine();

            return text != null && text.Trim().ToLower() == "так";
        }

        // Видаляє замовлення за номером зі зсувом усіх масивів. count — ref, бо він зменшується.
        // Три перевірки (порожнє сховище, неіснуючий номер, відмова) виходять з методу одразу,
        // тому основний код лишається без вкладених if.
        static void DeleteRequest(ref int count)
        {
            if (!RequireAdmin())
            {
                return;   // захист у самому методі, а не лише в меню
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер замовлення", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Замовлення №{id} не знайдено.");
                return;
            }

            if (!Confirm($"Видалити замовлення №{id} ({brands[index]}, {plates[index]})?"))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // Усе, що стоїть після видаленого, зсуваємо на одну позицію вліво.
            // Цикл іде до count - 1: на останньому витку береться i + 1.
            // Зсуваємо ВСІ паралельні масиви в одному циклі, інакше записи перемішаються.
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                brands[i] = brands[i + 1];
                plates[i] = plates[i + 1];
                workIds[i] = workIds[i + 1];
                dates[i] = dates[i + 1];
                labor[i] = labor[i + 1];
                parts[i] = parts[i + 1];
                statuses[i] = statuses[i + 1];
            }

            // Остання комірка тепер поза count — наступне додавання її перезапише
            count--;
            unsaved = true;

            Console.WriteLine($"Замовлення №{id} видалено. Лишилося записів: {count}.");
        }

        // Один прохід по масивах: рахує все для підсумків і віддає через out-параметри.
        // monthTotals — масив на catCount елементів (по одному на вид із довідника), який метод
        // заповнює (масив передається посиланням): сума (роботи + запчастини) за вказаний місяць.
        // Нічого не виводить. Для порожнього сховища присвоює нулі й -1 та виходить.
        static void CalculateSummary(int[] workCodes, DateTime[] acceptDates, double[] laborCosts,
            double[] partsCosts, int count, int year, int month, double[] monthTotals,
            out double maxLabor, out int maxIndex, out double minLabor, out int minIndex,
            out double averageLabor)
        {
            for (int k = 0; k < monthTotals.Length; k++)
            {
                monthTotals[k] = 0;
            }

            maxLabor = 0;
            maxIndex = -1;
            minLabor = 0;
            minIndex = -1;
            averageLabor = 0;

            if (count == 0)
            {
                return;   // порожній набір: звертатися до laborCosts[0] не можна
            }

            // Початкові значення беремо з першого елемента, а не з нуля
            maxLabor = laborCosts[0];
            maxIndex = 0;
            minLabor = laborCosts[0];
            minIndex = 0;

            double sum = 0;   // накопичувач оголошено до циклу

            for (int i = 0; i < count; i++)
            {
                sum += laborCosts[i];

                if (laborCosts[i] > maxLabor)
                {
                    maxLabor = laborCosts[i];
                    maxIndex = i;
                }
                if (laborCosts[i] < minLabor)
                {
                    minLabor = laborCosts[i];
                    minIndex = i;
                }

                bool inMonth = acceptDates[i].Year == year && acceptDates[i].Month == month;
                int kind = CategoryIndex(workCodes[i]);
                if (inMonth && kind >= 0 && kind < monthTotals.Length)
                {
                    monthTotals[kind] += laborCosts[i] + partsCosts[i];
                }
            }

            averageLabor = sum / count;   // count > 0, ділення на нуль неможливе
        }

        // Виводить підсумки: кількість, суми по видах робіт за місяць, найбільше й найменше, середнє
        static void PrintSummary(int count)
        {
            if (!RequireLogin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Записів поки немає, підсумків немає.");
                return;
            }

            DateTime today = DateTime.Today;
            double[] monthTotals = new double[catCount];
            double maxLabor, minLabor, averageLabor;
            int maxIndex, minIndex;

            CalculateSummary(workIds, dates, labor, parts, count, today.Year, today.Month, monthTotals,
                out maxLabor, out maxIndex, out minLabor, out minIndex, out averageLabor);

            double all = 0;

            Console.WriteLine("Підсумки");
            Console.WriteLine($"Записів: {count}");
            Console.WriteLine($"Сума по видах робіт за {today:MM.yyyy} (роботи + запчастини):");
            for (int k = 0; k < monthTotals.Length; k++)
            {
                Console.WriteLine($"  {Fit(catNames[k], 15)}{monthTotals[k],12:F2} грн");
                all += monthTotals[k];
            }
            Console.WriteLine($"  {"разом",-15}{all,12:F2} грн");
            Console.WriteLine($"Найбільша вартість робіт: {maxLabor:F2} грн (замовлення №{ids[maxIndex]})");
            Console.WriteLine($"Найменша вартість робіт: {minLabor:F2} грн (замовлення №{ids[minIndex]})");
            Console.WriteLine($"Середня вартість робіт: {averageLabor:F2} грн");
        }

        // Розбирає дійсне число: крапка й кома однаково приймаються як роздільник.
        // NaN та нескінченність відхиляються.
        static bool TryParseDouble(string text, out double value)
        {
            value = 0;

            if (text == null)
            {
                return false;
            }

            text = text.Trim().Replace(',', '.');
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        // Розбирає дату у форматі дд.мм.рррр
        static bool TryParseDate(string text, out DateTime value)
        {
            if (text != null)
            {
                text = text.Trim();
            }
            return DateTime.TryParseExact(text, "d.M.yyyy", CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out value);
        }

        // Перевіряє, що статус — один із допустимих
        static bool IsValidStatus(string text)
        {
            return text == "прийнято" || text == "в роботі" || text == "виконано";
        }

        // Читає дійсне число з клавіатури в межах [min, max].
        // Питає знову, доки не отримає прийнятне значення.
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write($"{prompt} ({min:0.##}–{max:0.##}): ");
                string text = Console.ReadLine();

                double value;
                if (!TryParseDouble(text, out value))
                {
                    Console.WriteLine("Помилка: потрібно ввести число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min:0.##} до {max:0.##}.");
                    continue;
                }
                return value;
            }
        }

        // Читає ціле число з клавіатури в межах [min, max].
        // Питає знову, доки не отримає прийнятне значення.
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write($"{prompt} ({min}–{max}): ");
                string text = Console.ReadLine();

                int value;
                if (!int.TryParse(text, out value))
                {
                    Console.WriteLine("Помилка: потрібно ввести ціле число.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                    continue;
                }
                return value;
            }
        }

        // Читає непорожній текст довжиною від minLength до maxLength.
        // Пробіли на краях обрізаються. Питає знову, доки не отримає прийнятне значення.
        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write($"{prompt} ({minLength}–{maxLength} символів): ");
                string text = Normalize(Console.ReadLine());

                if (string.IsNullOrEmpty(text))
                {
                    Console.WriteLine("Помилка: значення не може бути порожнім.");
                    continue;
                }
                if (text.Length < minLength || text.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: довжина має бути від {minLength} до {maxLength} символів.");
                    continue;
                }
                return text;
            }
        }

        // Перевіряє, що в рядку є тільки літери й цифри
        static bool OnlyLettersAndDigits(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsLetterOrDigit(text[i]))
                {
                    return false;
                }
            }
            return true;
        }

        // Читає держномер: 4–10 літер і цифр без пробілів, приводить до верхнього регістру
        static string ReadPlate(string prompt)
        {
            while (true)
            {
                string text = ReadText(prompt, 4, 10).ToUpper();

                if (OnlyLettersAndDigits(text))
                {
                    return text;
                }
                Console.WriteLine("Помилка: допускаються лише літери й цифри, без пробілів.");
            }
        }

        // Читає дату у форматі дд.мм.рррр в межах [min, max]
        static DateTime ReadDate(string prompt, DateTime min, DateTime max)
        {
            while (true)
            {
                Console.Write($"{prompt} ({min:dd.MM.yyyy}–{max:dd.MM.yyyy}): ");
                string text = Console.ReadLine();

                DateTime value;
                if (!TryParseDate(text, out value))
                {
                    Console.WriteLine("Помилка: введіть дату у форматі дд.мм.рррр, наприклад 05.11.2026.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: дата має бути від {min:dd.MM.yyyy} до {max:dd.MM.yyyy}.");
                    continue;
                }
                return value;
            }
        }

        // Читає статус: прийнято, в роботі або виконано (регістр не важливий)
        static string ReadStatus(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine()).ToLower();

                if (IsValidStatus(text))
                {
                    return text;
                }
                Console.WriteLine("Помилка: допустимі статуси — прийнято, в роботі, виконано.");
            }
        }
    }
}