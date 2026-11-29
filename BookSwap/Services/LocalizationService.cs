using System.Collections.Generic;

namespace BookSwap.Services
{
    public class LocalizationService
    {
        private readonly Dictionary<string, Dictionary<string, string>> translations =
            new()
            {
                ["en"] = new()
                {
                    ["MyLibrary"] = "My Library",
                    ["AddBook"] = "+ Add Book",
                    ["AllBooks"] = "All Books",
                    ["Available"] = "Available",
                    ["Hidden"] = "Hidden",
                    ["View"] = "View",
                    ["Edit"] = "Edit",
                    ["Delete"] = "Delete",
                    ["Show"] = "Show",
                    ["Hide"] = "Hide",
                    ["Reserved"] = "Reserved",
                    ["Exchanged"] = "Exchanged",
                    ["NoBooksFound"] = "No books found",
                    ["SearchPlaceholder"] = "Search by title or author...",
                    ["TotalBooks"] = "Total: {0} books",
                    ["DeleteConfirm"] = "Delete this book?",
                    ["NoBooksCategory"] = "You have no books in this category yet",
                    ["TryAnotherSearch"] = "Try searching for another title or author"
                },

                ["uk"] = new()
                {
                    ["MyLibrary"] = "Моя бібліотека",
                    ["AddBook"] = "+ Додати книгу",
                    ["AllBooks"] = "Усі книги",
                    ["Available"] = "Доступні",
                    ["Hidden"] = "Приховані",
                    ["View"] = "Переглянути",
                    ["Edit"] = "Редагувати",
                    ["Delete"] = "Видалити",
                    ["Show"] = "Показати",
                    ["Hide"] = "Приховати",
                    ["Reserved"] = "Зарезервована",
                    ["Exchanged"] = "Обміняна",
                    ["NoBooksFound"] = "Книг не знайдено",
                    ["SearchPlaceholder"] = "Пошук за назвою або автором...",
                    ["TotalBooks"] = "Усього: {0} книг",
                    ["DeleteConfirm"] = "Видалити цю книгу?",
                    ["NoBooksCategory"] = "У цій категорії поки немає книг",
                    ["TryAnotherSearch"] = "Спробуйте ввести іншу назву або ім'я автора"
                }
            };

        public string Get(string key, string culture)
        {
            culture = culture == "uk" ? "uk" : "en";

            return translations[culture].GetValueOrDefault(key, key);
        }

        public string Get(string key, string culture, int count)
        {
            return Get(key, culture).Replace("{0}", count.ToString());
        }
    }
}