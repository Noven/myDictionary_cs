using System.Text.Json;
using System.IO;

class Program
{

    public class DictionaryLanguage
    {
        public string SourceLanguage { get; set; }
        public string TargetLanguage { get; set; }
        public Dictionary<string, List<string>> Words { get; set; }

        public DictionaryLanguage()
        {
            Words = new Dictionary<string, List<string>>();
        }
        public DictionaryLanguage(string sourceLanguage, string targetLanguage)
        {
            if (string.IsNullOrWhiteSpace(sourceLanguage))
                throw new ArgumentException("Помилка! Вхідна мова недійсна!");

            if (string.IsNullOrWhiteSpace(targetLanguage))
                throw new ArgumentException("Помилка! Цільова мова недійсна!");
                    
            SourceLanguage = sourceLanguage;
            TargetLanguage = targetLanguage;
            Words = new Dictionary<string, List<string>>();
        }
        
        private string Normalize(string value)
        {
            return value.Trim().ToLowerInvariant();
        }
        
        public bool AddWord(string word, string translation)
        {
            if (string.IsNullOrWhiteSpace(word) || string.IsNullOrWhiteSpace(translation)) return false;
            
            word = Normalize(word);
            translation = Normalize(translation);

            if (!Words.ContainsKey(word))
            {
                Words[word] = new List<string>();
                Words[word].Add(translation);
                return  true;
            }

            if (!Words[word].Contains(translation))
            {
                Words[word].Add(translation);
                return true;
            }
            
            return false;
        }

        public void RemoveWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) 
                throw new ArgumentException("Слово не може бути порожнім");
            
            word = Normalize(word);
            
            if(!Words.ContainsKey(word)) 
                throw new InvalidOperationException("Такого слова не існує");
            
            Words.Remove(word);
        }

        public void RemoveTranslation(string word, string translation)
        {
            if (string.IsNullOrWhiteSpace(word) || string.IsNullOrWhiteSpace(translation))
                throw new ArgumentException("Слово та переклад не можуть бути порожніми");

            word = Normalize(word);
            translation = Normalize(translation);
            
            if (!Words.TryGetValue(word, out var translations))
                throw new InvalidOperationException("Такого слова не існує");

            if (!translations.Contains(translation))
                throw new InvalidOperationException("Такого перекладу не існує");

            if (translations.Count <= 1)
                throw new InvalidOperationException("Не можна видалити останній переклад слова");

            translations.Remove(translation);
        }

        public bool ReplaceWord(string oldWord, string newWord)
        {
            if (string.IsNullOrWhiteSpace(oldWord) || string.IsNullOrWhiteSpace(newWord))
                return false;

            oldWord = Normalize(oldWord);
            newWord = Normalize(newWord);

            if (!Words.ContainsKey(oldWord) || Words.ContainsKey(newWord))
                return false;

            var translations = Words[oldWord];
            Words.Remove(oldWord);
            Words[newWord] = translations;
            
            return true;
        }

        public bool ReplaceTranslation(string word, string oldTranslation, string newTranslation)
        {
            if (string.IsNullOrWhiteSpace(word) ||
                string.IsNullOrWhiteSpace(oldTranslation) ||
                string.IsNullOrWhiteSpace(newTranslation))
                return false;

            word = Normalize(word);
            oldTranslation = Normalize(oldTranslation);
            newTranslation = Normalize(newTranslation);

            if (!Words.TryGetValue(word, out var translations))
                return false;

            if (!translations.Contains(oldTranslation) || translations.Contains(newTranslation))
                return false;

            int index = translations.IndexOf(oldTranslation);
            translations[index] = newTranslation;
            
            return true;
        }
        
        public List<string> FindTranslations(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return new List<string>();
            
            word = Normalize(word);
            
            if (Words.ContainsKey(word))
                return new List<string>(Words[word]);
            
            return new List<string>();
        }
    }


    public class DictionaryManager
    {
        public List<DictionaryLanguage> Dictionaries { get; }

        public DictionaryManager()
        {
            Dictionaries = new List<DictionaryLanguage>();
        }

        public void CreateDictionary(string sourceLanguage, string targetLanguage)
        {
            if (string.IsNullOrWhiteSpace(sourceLanguage) || string.IsNullOrWhiteSpace(targetLanguage)) return;
            
            var normalizedSource = sourceLanguage.ToLower().Trim();
            var normalizedTarget = targetLanguage.ToLower().Trim();
            
            if(Dictionaries.Any(d => 
                   d.SourceLanguage.ToLower() == normalizedSource && 
                   d.TargetLanguage.ToLower() == normalizedTarget))
                return;
            
            Dictionaries.Add(new DictionaryLanguage(normalizedSource, normalizedTarget));
        }

        public void SaveToFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) 
                throw new ArgumentException("Шлях до файлу не може бути порожнім!");

            string json = JsonSerializer.Serialize(Dictionaries);
            File.WriteAllText(path, json);
        }

        public void LoadFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) 
                throw new ArgumentException("Шлях до файлу не може бути порожнім!");

            if (!File.Exists(path))
                throw new FileNotFoundException("Файл не знайдено!");

            string json = File.ReadAllText(path);

            var data = JsonSerializer.Deserialize<List<DictionaryLanguage>>(json);

            if (data == null)
                throw new InvalidOperationException("Не вдалося зчитати дані з файлу!");

            Dictionaries.Clear();
            Dictionaries.AddRange(data);
        }

        public void ExportWord(string word, string path)
        {
            if (string.IsNullOrWhiteSpace(word))
                throw new ArgumentException("Слово для експорту не може бути порожнім");

            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Шлях до файлу не може бути порожнім!");

            var dictionary = Dictionaries.Find(d =>
                d.FindTranslations(word).Count > 0);

            if (dictionary == null)
                throw new InvalidOperationException($"Слово '{word}' не знайдено в жодному словнику!");

            var translations = dictionary.FindTranslations(word);

            var exportObject = new
            {
                Word = word,
                Translations = translations,
                SourceLanguage = dictionary.SourceLanguage,
                TargetLanguage = dictionary.TargetLanguage
            };
            
            string json = JsonSerializer.Serialize(exportObject);
            File.WriteAllText(path, json);
        }
    }
    
    
    
    
    
    static void Main(string[] args)
    {
        DictionaryManager manager = new DictionaryManager();
        
        const string DataFile = "DataDictionaries.json";
        
        bool isRunning = true;
        while (isRunning)
        {
            Console.Clear();
            
            Console.WriteLine("=== ГОЛОВНЕ МЕНЮ ===");
            Console.WriteLine("[1] Створити словник");
            Console.WriteLine("[2] Показати словники");
            Console.WriteLine("[3] Вибрати словник");
            Console.WriteLine("[4] Завантажити з файлу");
            Console.WriteLine("[5] Зберегти у файл");
            Console.WriteLine("\n[0] Вихід");
            Console.Write("> ");
            
            string input = Console.ReadLine();

            switch (input)
            {
                case "1":
                    Console.WriteLine("=== Створення словника ===");
                    Console.Write("Введіть мову з якої треба перекласти: ");
                    string sourceLang = Console.ReadLine();
                    
                    Console.Write("Введіть мову на яку треба перекласти: ");
                    string  targetLang = Console.ReadLine();
                    
                    manager.CreateDictionary(sourceLang, targetLang);
                    Pause();
                    break;
                
                case "2":
                    Console.WriteLine($"=== Показ словників ===");
                    
                    if (manager.Dictionaries.Count == 0)
                        Console.WriteLine("Словники відсутні 🤷🏻‍♂️");

                    for (int i = 0; i < manager.Dictionaries.Count; i++)
                    {
                        Console.WriteLine($"[{i+1}] {manager.Dictionaries[i].SourceLanguage} -> {manager.Dictionaries[i].TargetLanguage}");
                    }
                    Pause();
                    break;
                
                case "3":
                    Console.WriteLine($"=== Вибір словника ===");
                    
                    if (manager.Dictionaries.Count == 0)
                        Console.WriteLine("Словники відсутні 🤷🏻‍♂️");
                    
                    for (int i = 0; i < manager.Dictionaries.Count; i++)
                    {
                        Console.WriteLine($"[{i+1}] {manager.Dictionaries[i].SourceLanguage} -> {manager.Dictionaries[i].TargetLanguage}");
                    }
                    
                    Console.Write($"Введіть індекс словника: ");
                    
                    if (!int.TryParse(Console.ReadLine(), out int index) ||
                        (index - 1) >= manager.Dictionaries.Count ||
                        (index - 1) < 0)
                    {
                        Console.WriteLine("❌ Помилка: введіть коректне число!");
                        Pause();
                        break; 
                    }
                    var selected = manager.Dictionaries[index - 1];
                    
                    bool inDictionaryMenu = true;
                    while (inDictionaryMenu)
                    {
                        Console.Clear();
                        
                        Console.WriteLine($"=== МЕНЮ СЛОВНИКА: {selected.SourceLanguage} -> {selected.TargetLanguage} ===");
                        Console.WriteLine("[1] Додати слово");
                        Console.WriteLine("[2] Замінити слово");
                        Console.WriteLine("[3] Замінити переклад");
                        Console.WriteLine("[4] Видалити слово");
                        Console.WriteLine("[5] Видалити переклад");
                        Console.WriteLine("[6] Знайти переклад");
                        Console.WriteLine("[7] Експорт слова");
                        Console.WriteLine("\n[0] Назад");
                        Console.Write("> ");
                        
                        string input2 = Console.ReadLine();

                        switch (input2)
                        {
                            case "1":
                                Console.WriteLine($"=== Додавання слова ===");
                                Console.Write($"Введіть слово (мова - {selected.SourceLanguage}): ");
                                string word = Console.ReadLine();
                                
                                Console.Write($"Введіть переклад (мова - {selected.TargetLanguage}): ");
                                string translate = Console.ReadLine();
                                
                                if (selected.AddWord(word, translate))
                                    Console.WriteLine($"✅ Успішно додано");
                                else
                                    Console.WriteLine($"❌ Сталася помилка!");
                                
                                Pause();
                                break;
                            
                            case "2":
                                Console.WriteLine($"=== Заміна слова ===");
                                Console.Write($"Введіть слово, яке потрібно замінити: ");
                                string oldWord = Console.ReadLine();
                                
                                Console.Write($"Введіть слово на яке замінюємо: ");
                                string newWord = Console.ReadLine();
                                
                                if (selected.ReplaceWord(oldWord, newWord))
                                    Console.WriteLine($"✅ Успішно замінено");
                                else
                                    Console.WriteLine($"❌ Сталася помилка!");
                                
                                Pause();
                                break;

                            case "3":
                                Console.WriteLine($"=== Заміна перекладу ===");
                                Console.Write($"Введіть слово в якому замінити переклад: ");
                                string wordChangeTr = Console.ReadLine();
                                
                                Console.Write($"Введіть старий переклад: ");
                                string oldTranslate = Console.ReadLine();
                                
                                Console.Write($"Введіть новий переклад: ");
                                string newTranslate = Console.ReadLine();
                                
                                if (selected.ReplaceTranslation(wordChangeTr, oldTranslate, newTranslate))
                                    Console.WriteLine($"✅ Успішно замінено");
                                else
                                    Console.WriteLine($"❌ Сталася помилка!");
                                
                                Pause();
                                break;

                            case "4":
                                Console.WriteLine($"=== Видалення слова ===");
                                Console.Write($"Введіть слово, яке потрібно видалити: ");
                                string removeWord = Console.ReadLine();
                                
                                try
                                {
                                    selected.RemoveWord(removeWord);
                                    Console.WriteLine("✅ Успішно видалено🗑️");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"❌ {ex.Message}");
                                }
                                
                                Pause();
                                break;

                            case "5":
                                Console.WriteLine($"=== Видалення перекладу ===");
                                Console.Write($"Введіть слово в якому видалити переклад: ");
                                string wordRemoveTr = Console.ReadLine();
                                
                                Console.Write($"Введіть переклад який видалити: ");
                                string translateRemove = Console.ReadLine();
                                
                                try
                                {
                                    selected.RemoveTranslation(wordRemoveTr, translateRemove);
                                    Console.WriteLine("✅ Успішно видалено🗑️");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"❌ {ex.Message}");
                                }
                                
                                Pause();
                                break;

                            case "6":
                                Console.WriteLine($"=== Пошук перекладів слова ===");
                                Console.Write("Введіть слово: ");
                                string w = Console.ReadLine();

                                var translations = selected.FindTranslations(w);

                                if (translations.Count == 0)
                                    Console.WriteLine("❌ Переклад не знайдено!");
                                else
                                {
                                    Console.WriteLine($"Переклади:");
                                    foreach (var t in translations)
                                        Console.WriteLine($"- {t}");
                                }
                                
                                Pause();
                                break;

                            case "7":
                                Console.WriteLine($"=== Експорт слова з перекладом ===");
                                Console.Write("Введіть слово: ");
                                string wordExport = Console.ReadLine();
                                string path = "Export Word.txt";
                                
                                try
                                {
                                    manager.ExportWord(wordExport, path);
                                    Console.WriteLine("✅ Слово експортовано");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"❌ Помилка: {ex.Message}");
                                }
                                
                                Pause();
                                break;

                            case "0":
                                inDictionaryMenu =  false;
                                break;

                            default:
                                Console.WriteLine("❌ Помилка вибору!");
                                Pause();
                                break;
                        }
                    }
                    break;
                
                case "4":
                    Console.WriteLine($"=== Завантаження з файлу ===");

                    try
                    {
                        manager.LoadFromFile(DataFile);
                        Console.WriteLine("✅ Словники завантажено");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Помилка: {ex.Message}");

                    }
                    
                    Pause();
                    break;
                
                case "5":
                    Console.WriteLine($"=== Збереження до файлу ===");

                    try
                    {
                        manager.SaveToFile(DataFile);
                        Console.WriteLine("✅ Словники збережено");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Помилка: {ex.Message}");

                    }
                    
                    Pause();
                    break;
                
                case "0":
                    Console.WriteLine("📚 Зберігаю дані...");
                    try
                    {
                        manager.SaveToFile(DataFile);
                        Console.WriteLine("✅ Дані збережено");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Помилка: {ex.Message}");

                    }
                    
                    Console.WriteLine("\nДо зустрічі👋...");
                    
                    isRunning = false;
                    break;
                
                default:
                    Console.WriteLine("❌ Помилка вибору!");
                    Pause();
                    break;
            }
        }

        void Pause()
        {
            Console.WriteLine("Натисніть будь-яку кнопку для продовження...");
            Console.ReadKey();
        }
       
        
        
        
        
    }
}