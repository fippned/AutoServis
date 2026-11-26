using System;
using System.Globalization;
using System.Text;

namespace AutoService
{
    internal class Program
    {
        const int Capacity = 100;        // скільки комірок виділено в кожному масиві
        const int MaxWorkTypeCode = 6;   // найбільший код виду робіт (довідник з'явиться в роботі 12)

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Паралельні масиви: по одному на кожне поле замовлення.
            // Замовлення номер i — це значення з індексом i в усіх масивах.
            int[] ids = new int[Capacity];              // номер замовлення
            string[] brands = new string[Capacity];     // марка авто
            string[] plates = new string[Capacity];     // держномер
            int[] workIds = new int[Capacity];          // код виду робіт (з довідника)
            DateTime[] dates = new DateTime[Capacity];  // дата прийому
            double[] labor = new double[Capacity];      // вартість робіт
            double[] parts = new double[Capacity];      // вартість запчастин
            string[] statuses = new string[Capacity];   // статус

            int count = 0;   // скільки комірок зайнято
            int nextId = 1;  // номер, який отримає наступне замовлення

            bool running = true;
            while (running)
            {
                ShowMenu(count);
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowRequests(ids, brands, plates, workIds, dates, labor, parts, statuses, count); Pause(); break;
                    case "2": AddRequest(ids, brands, plates, workIds, dates, labor, parts, statuses, ref count, ref nextId); Pause(); break;
                    case "3": case "4": case "5": case "6": case "7": case "8": case "9": case "10": ShowNotImplemented(); Pause(); break;
                    case "11": FillSampleData(ids, brands, plates, workIds, dates, labor, parts, statuses, ref count, ref nextId); Pause(); break;
                    case "0": running = false; break;
                    default: ShowUnknownChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню й кількість записів
        static void ShowMenu(int count)
        {
            Console.WriteLine("=== Автосервіс ===");
            Console.WriteLine($"Записів: {count} з {Capacity}");
            Console.WriteLine("1 — показати всі записи");
            Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            Console.WriteLine("4 — змінити запис");
            Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            Console.WriteLine("7 — зберегти у файл");
            Console.WriteLine("8 — завантажити з файлу");
            Console.WriteLine("9 — експорт у CSV");
            Console.WriteLine("10 — довідник видів робіт");
            Console.WriteLine("11 — заповнити тестовими даними");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Повідомляє, що пункт ще не реалізовано
        static void ShowNotImplemented()
        {
            Console.WriteLine("Цей пункт поки не зроблено.");
        }

        // Повідомляє, що такого пункту меню немає
        static void ShowUnknownChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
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
        static void AddRequest(int[] ids, string[] brands, string[] plates, int[] workIds, DateTime[] dates,
            double[] labor, double[] parts, string[] statuses,
            ref int count, ref int nextId)
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            // Спершу збираємо всі значення в локальні змінні...
            string brand = ReadText("Марка авто", 2, 12);
            string plate = ReadPlate("Держномер");
            int workId = ReadInt("Код виду робіт", 1, MaxWorkTypeCode);
            DateTime date = ReadDate("Дата прийому", new DateTime(2000, 1, 1), DateTime.Today);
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

            Console.WriteLine($"Додано замовлення №{ids[count - 1]}.");
        }

        // Виводить усі замовлення таблицею з вирівняними стовпцями й кількістю записів
        static void PrintRequests(int[] ids, string[] brands, string[] plates, int[] workIds, DateTime[] dates,
            double[] labor, double[] parts, string[] statuses,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine($"{"№",4} {"Марка",-13}{"Держномер",-11}{"Вид",4}{"Дата",11}{"Роботи",11}{"Запчастини",11} {"Статус",-10}");

            // Обходимо до count, а не до ids.Length
            for (int i = 0; i < count; i++)
            {
                Console.WriteLine($"{ids[i],4} {brands[i],-13}{plates[i],-11}{workIds[i],4}{dates[i],11:dd.MM.yyyy}{labor[i],11:F2}{parts[i],11:F2} {statuses[i],-10}");
            }

            Console.WriteLine($"\nЗаписів: {count}.");
        }

        // Заповнює сховище 7 готовими замовленнями без запитань (дати відраховуються від сьогодні).
        // Один запис навмисно давній — він не потрапляє в підсумок поточного місяця.
        static void FillSampleData(int[] ids, string[] brands, string[] plates, int[] workIds, DateTime[] dates,
            double[] labor, double[] parts, string[] statuses,
            ref int count, ref int nextId)
        {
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

            for (int i = 0; i < sampleBrands.Length; i++)
            {
                ids[count] = nextId;
                brands[count] = sampleBrands[i];
                plates[count] = samplePlates[i];
                workIds[count] = sampleWorkIds[i];
                dates[count] = DateTime.Today.AddDays(-sampleDaysAgo[i]);
                labor[count] = sampleLabor[i];
                parts[count] = sampleParts[i];
                statuses[count] = sampleStatuses[i];

                count++;
                nextId++;
            }

            Console.WriteLine($"Додано тестових записів: {sampleBrands.Length}. Усього: {count}.");
        }

        // Рахує суму (роботи + запчастини) по замовленнях виду workId за вказаний місяць.
        // Нічого не виводить. Для порожнього сховища повертає 0 — ділення тут немає.
        static double CalculateMonthTotal(int[] workIds, DateTime[] dates, double[] labor, double[] parts,
            int count, int workId, int year, int month)
        {
            double total = 0;

            for (int i = 0; i < count; i++)
            {
                if (workIds[i] == workId && dates[i].Year == year && dates[i].Month == month)
                {
                    total += labor[i] + parts[i];
                }
            }
            return total;
        }

        // Виводить суму по кожному виду робіт за поточний місяць і загальну суму
        static void PrintMonthTotals(int[] workIds, DateTime[] dates, double[] labor, double[] parts, int count)
        {
            DateTime today = DateTime.Today;
            double all = 0;

            Console.WriteLine($"Сума по видах робіт за {today:MM.yyyy} (роботи + запчастини):");
            for (int code = 1; code <= MaxWorkTypeCode; code++)
            {
                double total = CalculateMonthTotal(workIds, dates, labor, parts, count, code, today.Year, today.Month);
                Console.WriteLine($"  вид {code}: {total,12:F2} грн");
                all += total;
            }
            Console.WriteLine($"  разом: {all,12:F2} грн");
        }

        // Виводить таблицю замовлень, а під нею — підсумок за місяць
        static void ShowRequests(int[] ids, string[] brands, string[] plates, int[] workIds, DateTime[] dates,
            double[] labor, double[] parts, string[] statuses,
            int count)
        {
            PrintRequests(ids, brands, plates, workIds, dates, labor, parts, statuses, count);

            if (count > 0)
            {
                Console.WriteLine();
                PrintMonthTotals(workIds, dates, labor, parts, count);
            }
        }
        // Читає дійсне число з клавіатури в межах [min, max].
        // Питає знову, доки не отримає прийнятне значення.
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write($"{prompt} ({min:0.##}–{max:0.##}): ");
                string text = Console.ReadLine();

                // Крапка й кома однаково приймаються як роздільник
                if (text != null)
                {
                    text = text.Trim().Replace(',', '.');
                }

                double value;
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value) || double.IsInfinity(value))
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
                string text = Console.ReadLine();

                if (text != null)
                {
                    text = text.Trim();
                }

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

                if (text != null)
                {
                    text = text.Trim();
                }

                DateTime value;
                if (!DateTime.TryParseExact(text, "d.M.yyyy", CultureInfo.InvariantCulture,
                                            DateTimeStyles.None, out value))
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
                string text = Console.ReadLine();

                if (text != null)
                {
                    text = text.Trim().ToLower();
                }

                if (text == "прийнято" || text == "в роботі" || text == "виконано")
                {
                    return text;
                }
                Console.WriteLine("Помилка: допустимі статуси — прийнято, в роботі, виконано.");
            }
        }
    }
}