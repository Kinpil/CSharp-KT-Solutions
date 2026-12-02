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
    public class Product
    {
        public string Article { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Category { get; set; } = string.Empty;
    }

    public static class TableReader
    {
        public static TableReaderBuilder<T> For<T>() where T : new()
        {
            return new TableReaderBuilder<T>();
        }
    }

    public class TableReaderBuilder<T> where T : new()
    {
        internal Stream? StreamSource;
        internal bool HasHeader;
        internal char DelimiterChar = ',';
        internal Encoding FileEncoding = Encoding.UTF8;
        
        internal ErrorStrategy ErrorStrategy = ErrorStrategy.SkipInvalidRows;
        internal Func<T, object>? ConflictKeySelector = null;
        internal ConflictStrategy ConflictStrategy = ConflictStrategy.None;
        internal Func<T, T, T>? ConflictTransformer = null;

        internal List<PropertyMapping<T>> PropertyMappings = new List<PropertyMapping<T>>();
        internal List<Func<T, string, bool>> GlobalValidations = new List<Func<T, string, bool>>();

        // Источник данных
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

        // Настройка маппинга
        public PropertyMapping<T> Map<R>(Expression<Func<T, R>> propertySelector)
        {
            var mapping = new PropertyMapping<T>(this, propertySelector);
            PropertyMappings.Add(mapping);
            return mapping; 
        }

        public TableReaderBuilder<T> Validate(Predicate<T> predicate, string errorMessage)
        {
            GlobalValidations.Add((obj, errMsg) => 
            {
                if (!predicate(obj)) throw new Exception(errMsg);
                return true;
            });
            return this;
        }

        public ErrorConfigBuilder<T> OnErrors() => new ErrorConfigBuilder<T>(this);
        
        public ConflictConfigBuilder<T, TKey> OnConflict<TKey>(Func<T, TKey> keySelector)
        {
            ConflictKeySelector = obj => keySelector(obj)!;
            return new ConflictConfigBuilder<T, TKey>(this);
        }

        public List<T> ToList()
        {
            if (StreamSource == null) throw new InvalidOperationException("Источник данных не задан.");

            var result = new List<T>();
            var seenKeys = new Dictionary<object, int>(); // храним индексы для обработки дубликатов

            using var reader = new StreamReader(StreamSource, FileEncoding);
            
            // Читаем заголовки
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

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cells = line.Split(DelimiterChar);
                T obj = new T();
                bool isRowValid = true;
                string errorMsg = "";

                foreach (var mapping in PropertyMappings)
                {
                    int colIndex = -1;
                    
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

                    string cellValue = colIndex >= 0 && colIndex < cells.Length ? cells[colIndex].Trim() : "";

                    if (string.IsNullOrEmpty(cellValue))
                    {
                        if (mapping.IsRequired)
                        {
                            isRowValid = false; errorMsg = $"Поле '{mapping.PropertyInfo.Name}' обязательно"; break;
                        }
                        else
                        {
                            if (mapping.DefaultValue != null)
                            {
                                mapping.PropertyInfo.SetValue(obj, mapping.DefaultValue);
                            }
                            continue;
                        }
                    }

                    try
                    {
                        object? convertedValue;
                        if (mapping.Converter != null)
                        {
                            convertedValue = mapping.Converter(cellValue);
                        }
                        else
                        {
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

                if (isRowValid && GlobalValidations.Count > 0)
                {
                    foreach (var validation in GlobalValidations)
                    {
                        try { validation(obj, "Ошибка валидации"); }
                        catch (Exception ex) { isRowValid = false; errorMsg = ex.Message; break; }
                    }
                }

                // Обработка ошибок
                if (!isRowValid)
                {
                    if (ErrorStrategy == ErrorStrategy.ThrowOnFirstError)
                        throw new Exception($"Ошибка данных: {errorMsg}");
                    else if (ErrorStrategy == ErrorStrategy.StopOnFirstError)
                        break; 
                    else
                        continue; 
                }

                // Обработка дубликатов
                if (ConflictKeySelector != null && ConflictStrategy != ConflictStrategy.None)
                {
                    object key = ConflictKeySelector(obj);
                    if (seenKeys.TryGetValue(key, out int existingIndex))
                    {
                        switch (ConflictStrategy)
                        {
                            case ConflictStrategy.SkipExisting:
                                continue; 
                            case ConflictStrategy.Fail:
                                throw new Exception($"Дубликат ключа: {key}");
                            case ConflictStrategy.UpdateExisting:
                                result[existingIndex] = obj; 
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
            // вытаскиваем PropertyInfo из дерева выражений
            var memberExpr = selector.Body as MemberExpression;
            PropertyInfo = memberExpr?.Member as PropertyInfo ?? throw new ArgumentException("Выражение должно указывать на свойство.");
        }

        public PropertyMapping<T> FromColumn(string columnName) { ColumnName = columnName; return this; }
        public PropertyMapping<T> FromColumn(int index) { ColumnIndex = index; return this; }
        public PropertyMapping<T> Required() { IsRequired = true; return this; }
        public PropertyMapping<T> Default(object value) { DefaultValue = value; return this; }
        public PropertyMapping<T> Convert(Func<string, object> converter) { Converter = converter; return this; }

        // методы для возврата в основную цепочку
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

    class Program
    {
        static void Main()
        {
            // тестовые данные с ошибками и дубликатом
            string csvData = "Артикул;Название;Цена;Категория\n" +
                             "A01;Хлеб;50;Еда\n" +
                             "A02;Молоко;80;Еда\n" +
                             "A03;Сыр;;Еда\n" + 
                             "A04;Телевизор;-500;Техника\n" + 
                             "A02;Молоко 2;90;Еда"; 

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvData));

            Console.WriteLine("Запуск Fluent API:");

            var result = TableReader
                .For<Product>()
                .FromCsv(stream)
                .WithHeader()
                .Delimiter(';')
                .Encoding(Encoding.UTF8)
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
                .Validate(
                    x => x.Price > 0,
                    "Цена должна быть больше нуля"
                )
                .OnErrors()
                    .SkipInvalidRows()
                .OnConflict(x => x.Article)
                    .UpdateExisting()
                .ToList();

            Console.WriteLine("\nРезультат:");
            foreach (var product in result)
            {
                Console.WriteLine($"Артикул: {product.Article}, Имя: {product.Name}, Цена: {product.Price}, Категория: {product.Category}");
            }
        }
    }
}