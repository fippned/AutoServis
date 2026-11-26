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
                    case "1": ShowNotImplemented(); Pause(); break;
                    case "2": ShowNotImplemented(); Pause(); break;
                    case "3": case "4": case "5": case "6": case "7": case "8": case "9": case "10": ShowNotImplemented(); Pause(); break;
                    case "11": ShowNotImplemented(); Pause(); break;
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