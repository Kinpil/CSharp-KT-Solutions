using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace KT10
{
    // ==========================================
    // КЛАССЫ ДЛЯ ДЕМОНСТРАЦИИ (ИЗ ПРИМЕРА)
    // ==========================================
    public class Product
    {
        public string Article { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Category { get; set; } = string.Empty;
    }

    // ==========================================
    // 1. ГЛАВНЫЙ КЛАСС (Точка входа)
    // ==========================================
    public static class TableReader
    {
        public static TableReaderBuilder<T> For<T>() where T : new()
        {
            return new TableReaderBuilder<T>();
        }
    }

    // ==========================================
    // 2. ОСНОВНОЙ СТРОИТЕЛЬ (Builder)
    // ==========================================
    public class TableReaderBuilder<T> where T : new()
    {
        internal Stream? StreamSource;
        internal bool HasHeader;
        internal char DelimiterChar = ',';
        internal Encoding FileEncoding = Encoding.UTF8;
        
        // Настройки ошибок и конфликтов
        internal ErrorStrategy ErrorStrategy = ErrorStrategy.SkipInvalidRows;
        internal Func<T, object>? ConflictKeySelector = null;
        internal ConflictStrategy ConflictStrategy = ConflictStrategy.None;
        internal Func<T, T, T>? ConflictTransformer = null;

        // Списки настроек
        internal List<PropertyMapping<T>> PropertyMappings = new List<PropertyMapping<T>>();
        internal List<Func<T, string, bool>> GlobalValidations = new List<Func<T, string, bool>>();
        
        // Временное хранилище для текущего маппинга
        internal PropertyMapping<T>? CurrentMapping;

        // --- Методы настройки источника ---
        public TableReaderBuilder<T> FromCsv(string path)
        {
            StreamSource = File.OpenRead(path);
            return this;
        }

        public TableReaderBuilder<T> FromCsv(Stream stream)
        {
            StreamSource = stream;
            return this;
        }

        public TableReaderBuilder<T> WithHeader()
        {
            HasHeader = true;
            return this;
        }

        public TableReaderBuilder<T> Delimiter(char delimiter)
        {
            DelimiterChar = delimiter;
            return this;
        }

        public TableReaderBuilder<T> Encoding(Encoding encoding)
        {
            FileEncoding = encoding;
            return this;
        }

        // --- Методы маппинга ---
        public PropertyMapping<T> Map<R>(Expression<Func<T, R>> propertySelector)
        {
            CurrentMapping = new PropertyMapping<T>(this, propertySelector);
            PropertyMappings.Add(CurrentMapping);
            return new PropertyMapping<T>(this, propertySelector); // Возвращаем для цепочки
        }

        // Глобальная валидация (проверяет весь объект целиком)
        public TableReaderBuilder<T> Validate(Predicate<T> predicate, string errorMessage)
        {
            GlobalValidations.Add((obj, errMsg) => 
            {
                if (!predicate(obj)) throw new Exception(errMsg);
                return true;
            });
            return this;
        }

        // --- Методы настройки ошибок и конфликтов ---
        public ErrorConfigBuilder<T> OnErrors() => new ErrorConfigBuilder<T>(this);
        
        public ConflictConfigBuilder<T, TKey> OnConflict<TKey>(Func<T, TKey> keySelector)
        {
            ConflictKeySelector = obj => keySelector(obj)!;
            return new ConflictConfigBuilder<T, TKey>(this);
        }

        // ==========================================
        // ГЛАВНЫЙ МЕТОД: Чтение и создание списка
        // ==========================================
        public List<T> ToList()
        {
            if (StreamSource == null) throw new InvalidOperationException("Источник данных не задан.");

            var result = new List<T>();
            var seenKeys = new Dictionary<object, int>(); // Для отслеживания дубликатов

            using var reader = new StreamReader(StreamSource, FileEncoding);
            
            // Читаем заголовки (если есть)
            Dictionary<string, int>? headers = null;
            if (HasHeader)
            {
                string headerLine = reader.ReadLine() ?? "";
                var headerCols = headerLine.Split(DelimiterChar);
                headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headerCols.Length; i++)
                {
                    headers[headerCols[i].Trim()] = i;
                }
            }

            // Читаем строки данных
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cells = line.Split(DelimiterChar);
                T obj = new T();
                bool isRowValid = true;
                string errorMsg = "";

                // 1. Заполняем свойства объекта
                foreach (var mapping in PropertyMappings)
                {
                    int colIndex = -1;
                    
                    // Ищем индекс колонки
                    if (mapping.ColumnName != null)
                    {
                        if (headers == null || !headers.TryGetValue(mapping.ColumnName, out colIndex))
                        {
                            isRowValid = false; errorMsg = $"Колонка '{mapping.ColumnName}' не найдена"; break;
                        }
                    }
                    else if (mapping.ColumnIndex.HasValue)
                    {
                        colIndex = mapping.ColumnIndex.Value;
                    }

                    // Получаем значение ячейки
                    string cellValue = colIndex >= 0 && colIndex < cells.Length ? cells[colIndex].Trim() : "";

                    // Проверка на Required
                    if (string.IsNullOrEmpty(cellValue))
                    {
                        if (mapping.IsRequired)
                        {
                            isRowValid = false; errorMsg = $"Поле '{mapping.PropertyInfo.Name}' обязательно"; break;
                        }
                        else
                        {
                            // Применяем значение по умолчанию, если есть
                            if (mapping.DefaultValue != null)
                            {
                                mapping.PropertyInfo.SetValue(obj, mapping.DefaultValue);
                            }
                            continue;
                        }
                    }

                    // Конвертируем и записываем
                    try
                    {
                        object? convertedValue;
                        if (mapping.Converter != null)
                        {
                            convertedValue = mapping.Converter(cellValue);
                        }
                        else
                        {
                            // Дефолтная конвертация (например, string в int или decimal)
                            Type targetType = Nullable.GetUnderlyingType(mapping.PropertyInfo.PropertyType) ?? mapping.PropertyInfo.PropertyType;
                            convertedValue = Convert.ChangeType(cellValue, targetType, CultureInfo.InvariantCulture);
                        }
                        
                        mapping.PropertyInfo.SetValue(obj, convertedValue);
                    }
                    catch (Exception)
                    {
                        isRowValid = false; errorMsg = $"Не удалось конвертировать '{cellValue}' для поля '{mapping.PropertyInfo.Name}'"; break;
                    }
                }

                // 2. Глобальные валидации
                if (isRowValid && GlobalValidations.Count > 0)
                {
                    foreach (var validation in GlobalValidations)
                    {
                        try { validation(obj, "Ошибка валидации"); }
                        catch (Exception ex) { isRowValid = false; errorMsg = ex.Message; break; }
                    }
                }

                // 3. Обработка ошибок
                if (!isRowValid)
                {
                    if (ErrorStrategy == ErrorStrategy.ThrowOnFirstError)
                        throw new Exception($"Ошибка данных: {errorMsg}");
                    else if (ErrorStrategy == ErrorStrategy.StopOnFirstError)
                        break; // Останавливаем чтение
                    else
                        continue; // SkipInvalidRows (по умолчанию)
                }

                // 4. Обработка дубликатов (Конфликтов)
                if (ConflictKeySelector != null && ConflictStrategy != ConflictStrategy.None)
                {
                    object key = ConflictKeySelector(obj);
                    if (seenKeys.TryGetValue(key, out int existingIndex))
                    {
                        switch (ConflictStrategy)
                        {
                            case ConflictStrategy.SkipExisting:
                                continue; // Игнорируем новую строку
                            case ConflictStrategy.Fail:
                                throw new Exception($"Дубликат ключа: {key}");
                            case ConflictStrategy.UpdateExisting:
                                result[existingIndex] = obj; // Заменяем старый объект новым
                                break;
                            case ConflictStrategy.Transform:
                                result[existingIndex] = ConflictTransformer!(result[existingIndex], obj);
                                break;
                        }
                    }
                    else
                    {
                        seenKeys[key] = result.Count;
                        result.Add(obj);
                    }
                }
                else
                {
                    result.Add(obj);
                }
            }

            return result;
        }
    }

    // ==========================================
    // 3. ВСПОМОГАТЕЛЬНЫЕ КЛАССЫ (Строители для Map, Errors, Conflict)
    // ==========================================
    public class PropertyMapping<T>
    {
        internal TableReaderBuilder<T> ParentBuilder;
        internal PropertyInfo PropertyInfo;
        internal string? ColumnName;
        internal int? ColumnIndex;
        internal bool IsRequired = false;
        internal object? DefaultValue = null;
        internal Func<string, object?>? Converter = null;

        public PropertyMapping(TableReaderBuilder<T> parent, LambdaExpression selector)
        {
            ParentBuilder = parent;
            var memberExpr = selector.Body as MemberExpression;
            PropertyInfo = memberExpr?.Member as PropertyInfo ?? throw new ArgumentException("Выражение должно указывать на свойство.");
        }

        public PropertyMapping<T> FromColumn(string columnName) { ColumnName = columnName; return this; }
        public PropertyMapping<T> FromColumn(int index) { ColumnIndex = index; return this; }
        public PropertyMapping<T> Required() { IsRequired = true; return this; }
        public PropertyMapping<T> Default(object value) { DefaultValue = value; return this; }
        public PropertyMapping<T> Convert(Func<string, object> converter) { Converter = converter; return this; }

        // Фасадные методы для возврата к основной цепочке
        public TableReaderBuilder<T> Done() => ParentBuilder;
        public PropertyMapping<T> Map<R>(Expression<Func<T, R>> selector) => ParentBuilder.Map(selector);
        public TableReaderBuilder<T> Validate(Predicate<T> pred, string err) => ParentBuilder.Validate(pred, err);
        public ErrorConfigBuilder<T> OnErrors() => ParentBuilder.OnErrors();
        public ConflictConfigBuilder<T, TKey> OnConflict<TKey>(Func<T, TKey> key) => ParentBuilder.OnConflict(key);
        public List<T> ToList() => ParentBuilder.ToList();
    }

    public class ErrorConfigBuilder<T>
    {
        private TableReaderBuilder<T> _parent;
        public ErrorConfigBuilder(TableReaderBuilder<T> parent) { _parent = parent; }
        
        public TableReaderBuilder<T> StopOnFirstError() { _parent.ErrorStrategy = ErrorStrategy.StopOnFirstError; return _parent; }
        public TableReaderBuilder<T> ThrowOnFirstError() { _parent.ErrorStrategy = ErrorStrategy.ThrowOnFirstError; return _parent; }
        public TableReaderBuilder<T> SkipInvalidRows() { _parent.ErrorStrategy = ErrorStrategy.SkipInvalidRows; return _parent; }
    }

    public class ConflictConfigBuilder<T, TKey>
    {
        private TableReaderBuilder<T> _parent;
        public ConflictConfigBuilder(TableReaderBuilder<T> parent) { _parent = parent; }
        
        public TableReaderBuilder<T> SkipExisting() { _parent.ConflictStrategy = ConflictStrategy.SkipExisting; return _parent; }
        public TableReaderBuilder<T> Fail() { _parent.ConflictStrategy = ConflictStrategy.Fail; return _parent; }
        public TableReaderBuilder<T> UpdateExisting() { _parent.ConflictStrategy = ConflictStrategy.UpdateExisting; return _parent; }
        public TableReaderBuilder<T> UpdateExisting(Func<T, T, T> transform) 
        { 
            _parent.ConflictStrategy = ConflictStrategy.Transform; 
            _parent.ConflictTransformer = transform; 
            return _parent; 
        }
    }

    public enum ErrorStrategy { SkipInvalidRows, StopOnFirstError, ThrowOnFirstError }
    public enum ConflictStrategy { None, SkipExisting, UpdateExisting, Transform, Fail }

    // ==========================================
    // ТЕСТОВАЯ ПРОГРАММА
    // ==========================================
    class Program
    {
        static void Main()
        {
            // Создаем фейковый CSV файл в памяти
            string csvData = "Артикул;Название;Цена;Категория\n" +
                             "A01;Хлеб;50;Еда\n" +
                             "A02;Молоко;80;Еда\n" +
                             "A03;Сыр;;Еда\n" + // Ошибка: нет цены (обязательное)
                             "A04;Телевизор;-500;Техника\n" + // Ошибка: цена < 0 (валидация)
                             "A02;Молоко 2;90;Еда"; // Дубликат артикула A02 (сработает UpdateExisting)

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvData));

            Console.WriteLine("--- Запуск Fluent API ---");

            var result = TableReader
                .For<Product>()
                .FromCsv(stream)
                .WithHeader()
                .Delimiter(';')
                .Encoding(Encoding.UTF8)

                // Мапим свойства
                .Map(x => x.Article)
                    .FromColumn("Артикул")
                    .Required()
                .Map(x => x.Name)
                    .FromColumn("Название")
                    .Required()
                .Map(x => x.Price)
                    .FromColumn("Цена")
                    .Required()
                    .Convert(x => decimal.Parse(x, CultureInfo.InvariantCulture))
                .Map(x => x.Category)
                    .FromColumn("Категория")
                    .Default("Без категории")

                // Глобальная валидация
                .Validate(
                    x => x.Price > 0,
                    "Цена должна быть больше нуля"
                )

                // Обработка ошибок
                .OnErrors()
                    .SkipInvalidRows()

                // Обработка конфликтов
                .OnConflict(x => x.Article)
                    .UpdateExisting()

                .ToList();

            // Вывод результатов
            Console.WriteLine("\n--- Результат парсинга ---");
            foreach (var product in result)
            {
                Console.WriteLine($"Артикул: {product.Article}, Имя: {product.Name}, Цена: {product.Price}, Категория: {product.Category}");
            }
            Console.WriteLine("\nГотово!");
        }
    }
}