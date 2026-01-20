using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ZooManager
{
    // ==========================================
    // 1. МОДЕЛІ ДАНИХ (Models)
    // ==========================================

    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
    }

    public class Animal
    {
        public int Id { get; set; }
        public string Name { get; set; }      // Кличка
        public string Species { get; set; }   // Вид (Лев, Тигр...)
        public int Age { get; set; }          // Вік
        public double Weight { get; set; }    // Вага
        public bool IsPredator { get; set; }  // Чи хижак

        public override string ToString()
        {
            string type = IsPredator ? "Хижак" : "Травоїдний";
            return $"{Id,-3} | {Name,-12} | {Species,-12} | {Age,-3} років | {Weight,-6} кг | {type}";
        }
    }

    // ==========================================
    // 2. СЕРВІС ДЛЯ РОБОТИ З ФАЙЛАМИ (Business Logic)
    // ==========================================

    public class ZooService
    {
        private const string UsersFile = "users.csv";
        private const string AnimalsFile = "animals.csv";

        private const string UsersHeader = "Id,Email,PasswordHash";
        private const string AnimalsHeader = "Id,Name,Species,Age,Weight,IsPredator";

        public ZooService()
        {
            // Створення файлів із шапками, якщо їх немає
            EnsureFileExists(UsersFile, UsersHeader);
            EnsureFileExists(AnimalsFile, AnimalsHeader);
        }

        private void EnsureFileExists(string path, string header)
        {
            if (!File.Exists(path))
            {
                File.WriteAllText(path, header + Environment.NewLine, Encoding.UTF8);
            }
        }

        // --- БЛОК АВТОРИЗАЦІЇ ---

        public bool Register(string email, string password)
        {
            var users = ReadUsers();
            if (users.Any(u => u.Email == email)) return false; // Такий email вже є

            int newId = users.Any() ? users.Max(u => u.Id) + 1 : 1;
            string hash = password.GetHashCode().ToString(); // Простий хеш для лаби

            string line = $"{newId},{email},{hash}";
            File.AppendAllText(UsersFile, line + Environment.NewLine, Encoding.UTF8);
            return true;
        }

        public bool Login(string email, string password)
        {
            var users = ReadUsers();
            string hash = password.GetHashCode().ToString();
            return users.Any(u => u.Email == email && u.PasswordHash == hash);
        }

        private List<User> ReadUsers()
        {
            var users = new List<User>();
            if (!File.Exists(UsersFile)) return users;

            var lines = File.ReadAllLines(UsersFile);
            foreach (var line in lines.Skip(1)) // Пропускаємо шапку
            {
                var parts = line.Split(',');
                if (parts.Length != 3) continue;

                if (int.TryParse(parts[0], out int id))
                {
                    users.Add(new User { Id = id, Email = parts[1], PasswordHash = parts[2] });
                }
            }
            return users;
        }

        // --- БЛОК CRUD ДЛЯ ТВАРИН ---

        // 1. Create (Додавання)
        public void AddAnimal(string name, string species, int age, double weight, bool isPredator)
        {
            var animals = GetAllAnimals();
            // Генерація унікального ID на основі файлу
            int newId = animals.Any() ? animals.Max(a => a.Id) + 1 : 1;

            string line = $"{newId},{name},{species},{age},{weight},{isPredator}";
            File.AppendAllText(AnimalsFile, line + Environment.NewLine, Encoding.UTF8);
        }

        // 2. Read (Зчитування)
        public List<Animal> GetAllAnimals()
        {
            var list = new List<Animal>();
            if (!File.Exists(AnimalsFile)) return list;

            var lines = File.ReadAllLines(AnimalsFile);

            // Починаємо з 1, щоб пропустити шапку
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                try
                {
                    var parts = line.Split(',');
                    // Валідація кількості полів
                    if (parts.Length != 6) continue;

                    list.Add(new Animal
                    {
                        Id = int.Parse(parts[0]),
                        Name = parts[1],
                        Species = parts[2],
                        Age = int.Parse(parts[3]),
                        Weight = double.Parse(parts[4]),
                        IsPredator = bool.Parse(parts[5])
                    });
                }
                catch
                {
                    // "Битий" рядок просто пропускаємо, не ламаючи програму
                }
            }
            return list;
        }

        // 3. Update (Редагування)
        public bool UpdateAnimal(int id, string newName, double newWeight)
        {
            var animals = GetAllAnimals();
            var target = animals.FirstOrDefault(a => a.Id == id);
            
            if (target == null) return false;

            target.Name = newName;
            target.Weight = newWeight;

            SaveAllAnimals(animals); // Повний перезапис файлу
            return true;
        }

        // 4. Delete (Видалення)
        public bool DeleteAnimal(int id)
        {
            var animals = GetAllAnimals();
            var target = animals.FirstOrDefault(a => a.Id == id);

            if (target == null) return false;

            animals.Remove(target);
            SaveAllAnimals(animals); // Повний перезапис файлу
            return true;
        }

        // 5. Search (Пошук)
        public List<Animal> Search(string keyword)
        {
            return GetAllAnimals()
                .Where(a => a.Name.ToLower().Contains(keyword.ToLower()) || 
                            a.Species.ToLower().Contains(keyword.ToLower()))
                .ToList();
        }

        // 6. Statistics (Статистика)
        public void ShowStats()
        {
            var animals = GetAllAnimals();
            if (!animals.Any())
            {
                Console.WriteLine("Даних немає.");
                return;
            }

            Console.WriteLine("\n=== СТАТИСТИКА ЗООПАРКУ ===");
            Console.WriteLine($"Всього тварин: {animals.Count}");
            Console.WriteLine($"Загальна вага: {animals.Sum(a => a.Weight)} кг");
            Console.WriteLine($"Середній вік: {animals.Average(a => a.Age):F1} років");
            Console.WriteLine($"Найстарша тварина: {animals.Max(a => a.Age)} років");
            Console.WriteLine($"Хижаків: {animals.Count(a => a.IsPredator)}");
            Console.WriteLine($"Травоїдних: {animals.Count(a => !a.IsPredator)}");
            Console.WriteLine("===========================\n");
        }

        // Допоміжний метод для повного перезапису файлу
        private void SaveAllAnimals(List<Animal> animals)
        {
            var lines = new List<string> { AnimalsHeader };
            foreach (var a in animals)
            {
                lines.Add($"{a.Id},{a.Name},{a.Species},{a.Age},{a.Weight},{a.IsPredator}");
            }
            File.WriteAllLines(AnimalsFile, lines, Encoding.UTF8);
        }
    }

    // ==========================================
    // 3. ГОЛОВНА ПРОГРАМА (User Interface)
    // ==========================================

    class Program
    {
        static ZooService service = new ZooService();

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8; // Щоб укр. мова відображалась коректно
            Console.Title = "Лабораторна №5 - Зоопарк (CSV)";

            // Меню авторизації
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== ВІТАЄМО В ЗООПАРКУ ===");
                Console.WriteLine("1. Вхід");
                Console.WriteLine("2. Реєстрація");
                Console.WriteLine("0. Вихід");
                Console.Write("Ваш вибір: ");
                
                string choice = Console.ReadLine();

                if (choice == "0") return;
                
                if (choice == "1")
                {
                    if (AuthLogin()) 
                    {
                        MainMenu(); // Перехід до основного меню
                    }
                }
                else if (choice == "2")
                {
                    AuthRegister();
                }
                
                if (choice != "1") // Пауза, якщо не перейшли в меню
                {
                    Console.WriteLine("Натисніть будь-яку клавішу...");
                    Console.ReadKey();
                }
            }
        }

        static bool AuthLogin()
        {
            Console.Write("\nEmail: ");
            string email = Console.ReadLine();
            Console.Write("Пароль: ");
            string pass = Console.ReadLine();

            if (service.Login(email, pass))
            {
                Console.WriteLine("Вхід успішний!");
                System.Threading.Thread.Sleep(1000);
                return true;
            }
            else
            {
                Console.WriteLine("Помилка: невірний email або пароль.");
                return false;
            }
        }

        static void AuthRegister()
        {
            Console.Write("\nВведіть новий Email: ");
            string email = Console.ReadLine();
            Console.Write("Введіть новий пароль: ");
            string pass = Console.ReadLine();

            if (service.Register(email, pass))
                Console.WriteLine("Реєстрація успішна! Тепер ви можете увійти.");
            else
                Console.WriteLine("Користувач з таким Email вже існує!");
        }

        static void MainMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== УПРАВЛІННЯ ЗООПАРКОМ ===");
                Console.WriteLine("1. Показати всіх тварин");
                Console.WriteLine("2. Додати тварину");
                Console.WriteLine("3. Редагувати тварину");
                Console.WriteLine("4. Видалити тварину");
                Console.WriteLine("5. Пошук");
                Console.WriteLine("6. Статистика");
                Console.WriteLine("0. Вихід з облікового запису");
                Console.Write("Оберіть дію: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        PrintList(service.GetAllAnimals());
                        break;
                    case "2":
                        UI_Add();
                        break;
                    case "3":
                        UI_Update();
                        break;
                    case "4":
                        UI_Delete();
                        break;
                    case "5":
                        UI_Search();
                        break;
                    case "6":
                        service.ShowStats();
                        Console.ReadKey();
                        break;
                    case "0":
                        return; // Повернення до меню входу
                    default:
                        Console.WriteLine("Невідома команда.");
                        break;
                }
            }
        }

        // --- UI МЕТОДИ ---

        static void PrintList(List<Animal> animals)
        {
            Console.WriteLine("\nСПИСОК ТВАРИН:");
            Console.WriteLine("----------------------------------------------------------------");
            Console.WriteLine("ID  | Ім'я         | Вид          | Вік        | Вага    | Тип");
            Console.WriteLine("----------------------------------------------------------------");
            
            if (animals.Count == 0)
                Console.WriteLine("Список порожній.");
            else
                foreach (var a in animals) Console.WriteLine(a);
            
            Console.WriteLine("----------------------------------------------------------------");
            Console.WriteLine("Натисніть клавішу для продовження...");
            Console.ReadKey();
        }

        static void UI_Add()
        {
            try
            {
                Console.WriteLine("\n--- ДОДАВАННЯ ТВАРИНИ ---");
                Console.Write("Кличка: ");
                string name = Console.ReadLine().Replace(",", ""); // Забираємо коми, щоб не ламати CSV

                Console.Write("Вид (Тигр, Слон...): ");
                string species = Console.ReadLine().Replace(",", "");

                Console.Write("Вік: ");
                int age = int.Parse(Console.ReadLine());

                Console.Write("Вага (кг): ");
                double weight = double.Parse(Console.ReadLine());

                Console.Write("Це хижак? (1 - так, 0 - ні): ");
                bool isPredator = Console.ReadLine() == "1";

                service.AddAnimal(name, species, age, weight, isPredator);
                Console.WriteLine("Успішно додано!");
            }
            catch
            {
                Console.WriteLine("Помилка введення даних! Перевірте, чи ви вводите числа там де треба.");
            }
            Console.ReadKey();
        }

        static void UI_Update()
        {
            Console.Write("\nВведіть ID тварини для редагування: ");
            if (int.TryParse(Console.ReadLine(), out int id))
            {
                Console.Write("Нова кличка: ");
                string name = Console.ReadLine().Replace(",", "");
                Console.Write("Нова вага: ");
                if(double.TryParse(Console.ReadLine(), out double w))
                {
                    if (service.UpdateAnimal(id, name, w))
                        Console.WriteLine("Дані оновлено!");
                    else
                        Console.WriteLine("Тварину з таким ID не знайдено.");
                }
                else Console.WriteLine("Некоректна вага.");
            }
            Console.ReadKey();
        }

        static void UI_Delete()
        {
            Console.Write("\nВведіть ID тварини для видалення: ");
            if (int.TryParse(Console.ReadLine(), out int id))
            {
                if (service.DeleteAnimal(id))
                    Console.WriteLine("Тварину видалено.");
                else
                    Console.WriteLine("Тварину з таким ID не знайдено.");
            }
            else
            {
                Console.WriteLine("Некоректний ID.");
            }
            Console.ReadKey();
        }

        static void UI_Search()
        {
            Console.Write("\nВведіть текст для пошуку (ім'я або вид): ");
            string query = Console.ReadLine();
            var results = service.Search(query);
            PrintList(results);
        }
    }
}