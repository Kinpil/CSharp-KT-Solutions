using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace KT11
{
    // ==========================================
    // 1. МОДЕЛИ ДЛЯ ТЕСТОВ
    // ==========================================
    public class Product
    {
        public string Article { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Category { get; set; } = string.Empty;
    }

    // ==========================================
    // 2. САМ КЛАСС TABLEREADER (ИЗ КТ10)
    // ==========================================
    public static class TableReader
    {
        public static TableReaderBuilder<T> For<T>() where T : new() => new TableReaderBuilder<T>();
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

        public TableReaderBuilder<T> FromCsv(Stream stream) { StreamSource = stream; return this; }
        public TableReaderBuilder<T> WithHeader() { HasHeader = true; return this; }
        public TableReaderBuilder<T> Delimiter(char delimiter) { DelimiterChar = delimiter; return this; }
        public TableReaderBuilder<T> Encoding(Encoding encoding) { FileEncoding = encoding; return this; }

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
            var seenKeys = new Dictionary<object, int>();

            using var reader = new StreamReader(StreamSource, FileEncoding);
            
            Dictionary<string, int>? headers = null;
            if (HasHeader)
            {
                string headerLine = reader.ReadLine() ?? "";
                var headerCols = headerLine.Split(DelimiterChar);
                headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headerCols.Length; i++) headers[headerCols[i].Trim()] = i;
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
                        if (mapping.IsRequired) { isRowValid = false; errorMsg = $"Поле '{mapping.PropertyInfo.Name}' обязательно"; break; }
                        else { if (mapping.DefaultValue != null) mapping.PropertyInfo.SetValue(obj, mapping.DefaultValue); continue; }
                    }

                    try
                    {
                        object? convertedValue;
                        if (mapping.Converter != null) convertedValue = mapping.Converter(cellValue);
                        else
                        {
                            Type targetType = Nullable.GetUnderlyingType(mapping.PropertyInfo.PropertyType) ?? mapping.PropertyInfo.PropertyType;
                            convertedValue = Convert.ChangeType(cellValue, targetType, CultureInfo.InvariantCulture);
                        }
                        mapping.PropertyInfo.SetValue(obj, convertedValue);
                    }
                    catch
                    {
                        isRowValid = false; errorMsg = $"Ошибка конвертации '{cellValue}' для '{mapping.PropertyInfo.Name}'"; break;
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

                if (!isRowValid)
                {
                    if (ErrorStrategy == ErrorStrategy.ThrowOnFirstError) throw new Exception($"Ошибка данных: {errorMsg}");
                    else if (ErrorStrategy == ErrorStrategy.StopOnFirstError) break;
                    else continue;
                }

                if (ConflictKeySelector != null && ConflictStrategy != ConflictStrategy.None)
                {
                    object key = ConflictKeySelector(obj);
                    if (seenKeys.TryGetValue(key, out int existingIndex))
                    {
                        switch (ConflictStrategy)
                        {
                            case ConflictStrategy.SkipExisting: continue;
                            case ConflictStrategy.Fail: throw new Exception($"Дубликат ключа: {key}");
                            case ConflictStrategy.UpdateExisting: result[existingIndex] = obj; break;
                            case ConflictStrategy.Transform: result[existingIndex] = ConflictTransformer!(result[existingIndex], obj); break;
                        }
                    }
                    else { seenKeys[key] = result.Count; result.Add(obj); }
                }
                else result.Add(obj);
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
            PropertyInfo = (selector.Body as MemberExpression)?.Member as PropertyInfo ?? throw new ArgumentException();
        }
        public PropertyMapping<T> FromColumn(string name) { ColumnName = name; return this; }
        public PropertyMapping<T> FromColumn(int index) { ColumnIndex = index; return this; }
        public PropertyMapping<T> Required() { IsRequired = true; return this; }
        public PropertyMapping<T> Default(object value) { DefaultValue = value; return this; }
        public PropertyMapping<T> Convert(Func<string, object> converter) { Converter = converter; return this; }
    }

    public class ErrorConfigBuilder<T>
    {
        private TableReaderBuilder<T> _p;
        public ErrorConfigBuilder(TableReaderBuilder<T> p) => _p = p;
        public TableReaderBuilder<T> StopOnFirstError() { _p.ErrorStrategy = ErrorStrategy.StopOnFirstError; return _p; }
        public TableReaderBuilder<T> ThrowOnFirstError() { _p.ErrorStrategy = ErrorStrategy.ThrowOnFirstError; return _p; }
        public TableReaderBuilder<T> SkipInvalidRows() { _p.ErrorStrategy = ErrorStrategy.SkipInvalidRows; return _p; }
    }

    public class ConflictConfigBuilder<T, TKey>
    {
        private TableReaderBuilder<T> _p;
        public ConflictConfigBuilder(TableReaderBuilder<T> p) => _p = p;
        public TableReaderBuilder<T> SkipExisting() { _p.ConflictStrategy = ConflictStrategy.SkipExisting; return _p; }
        public TableReaderBuilder<T> Fail() { _p.ConflictStrategy = ConflictStrategy.Fail; return _p; }
        public TableReaderBuilder<T> UpdateExisting() { _p.ConflictStrategy = ConflictStrategy.UpdateExisting; return _p; }
        public TableReaderBuilder<T> UpdateExisting(Func<T, T, T> t) { _p.ConflictStrategy = ConflictStrategy.Transform; _p.ConflictTransformer = t; return _p; }
    }

    public enum ErrorStrategy { SkipInvalidRows, StopOnFirstError, ThrowOnFirstError }
    public enum ConflictStrategy { None, SkipExisting, UpdateExisting, Transform, Fail }


    // ==========================================
    // 3. МИНИ-ФРЕЙМВОРК ДЛЯ ТЕСТОВ
    // ==========================================
    public static class Assert
    {
        public static void Equal<T>(T expected, T actual, string message = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"Assert.Equal провален. Ожидалось: '{expected}', Получено: '{actual}'. {message}");
        }

        public static void IsTrue(bool condition, string message = "")
        {
            if (!condition) throw new Exception($"Assert.IsTrue провален. {message}");
        }

        public static void Throws<TException>(Action action, string message = "") where TException : Exception
        {
            try { action(); }
            catch (TException) { return; } // Успех, поймали нужное исключение
            catch (Exception ex) { throw new Exception($"Assert.Throws провален. Ожидалось {typeof(TException).Name}, но получено {ex.GetType().Name}. {message}"); }
            
            throw new Exception($"Assert.Throws провален. Ожидалось исключение {typeof(TException).Name}, но ничего не было выброшено. {message}");
        }
    }

    // ==========================================
    // 4. НАБОР ТЕСТОВ (17 ШТУК)
    // ==========================================
    public class TableReaderTests
    {
        // Вспомогательный метод для создания потока из строки
        private Stream CreateStream(string data) => new MemoryStream(Encoding.UTF8.GetBytes(data));

        // 1. Базовое чтение и маппинг по имени
        public void Test_BasicRead() {
            var stream = CreateStream("A1,Name1\nA2,Name2");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .ToList();
            Assert.Equal(2, result.Count);
            Assert.Equal("A1", result[0].Article);
        }

        // 2. Чтение с заголовками
        public void Test_WithHeader() {
            var stream = CreateStream("Артикул,Название\nA1,Name1");
            var result = TableReader.For<Product>().FromCsv(stream).WithHeader()
                .Map(x => x.Article).FromColumn("Артикул")
                .Map(x => x.Name).FromColumn("Название")
                .ToList();
            Assert.Equal("Name1", result[0].Name);
        }

        // 3. Кастомный разделитель
        public void Test_CustomDelimiter() {
            var stream = CreateStream("A1;Name1\nA2;Name2");
            var result = TableReader.For<Product>().FromCsv(stream).Delimiter(';')
                .Map(x => x.Article).FromColumn(0)
                .ToList();
            Assert.Equal(2, result.Count);
        }

        // 4. Значение по умолчанию (Default)
        public void Test_DefaultValue() {
            var stream = CreateStream("A1,\nA2,Name2"); // У первой строки пустое имя
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1).Default("Без имени")
                .ToList();
            Assert.Equal("Без имени", result[0].Name);
        }

        // 5. Кастомная конвертация (Convert)
        public void Test_CustomConvert() {
            var stream = CreateStream("A1,100.50");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Price).FromColumn(1).Convert(s => decimal.Parse(s, CultureInfo.InvariantCulture))
                .ToList();
            Assert.Equal(100.50m, result[0].Price);
        }

        // 6. Ошибка Required (стратегия Skip по умолчанию)
        public void Test_Required_Skip() {
            var stream = CreateStream("A1,\nA2,Name2"); // У первой нет имени
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1).Required()
                .ToList();
            Assert.Equal(1, result.Count); // Должна остаться только вторая
            Assert.Equal("A2", result[0].Article);
        }

        // 7. Ошибка Required (стратегия Throw)
        public void Test_Required_Throw() {
            var stream = CreateStream("A1,"); // Нет имени
            Assert.Throws<Exception>(() => {
                TableReader.For<Product>().FromCsv(stream)
                    .Map(x => x.Article).FromColumn(0)
                    .Map(x => x.Name).FromColumn(1).Required()
                    .OnErrors().ThrowOnFirstError()
                    .ToList();
            });
        }

        // 8. Валидация (успех)
        public void Test_Validation_Success() {
            var stream = CreateStream("A1,Name1,100");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .Map(x => x.Price).FromColumn(2)
                .Validate(p => p.Price > 0, "Цена > 0")
                .ToList();
            Assert.Equal(1, result.Count);
        }

        // 9. Валидация (ошибка -> Skip)
        public void Test_Validation_Skip() {
            var stream = CreateStream("A1,Name1,-50");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .Map(x => x.Price).FromColumn(2)
                .Validate(p => p.Price > 0, "Цена > 0")
                .OnErrors().SkipInvalidRows()
                .ToList();
            Assert.Equal(0, result.Count);
        }

        // 10. Конфликт ключей: SkipExisting
        public void Test_Conflict_SkipExisting() {
            var stream = CreateStream("A1,Первый\nA1,Второй");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .OnConflict(x => x.Article).SkipExisting()
                .ToList();
            Assert.Equal(1, result.Count);
            Assert.Equal("Первый", result[0].Name);
        }

        // 11. Конфликт ключей: UpdateExisting
        public void Test_Conflict_UpdateExisting() {
            var stream = CreateStream("A1,Первый\nA1,Второй");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .OnConflict(x => x.Article).UpdateExisting()
                .ToList();
            Assert.Equal(1, result.Count);
            Assert.Equal("Второй", result[0].Name);
        }

        // 12. Конфликт ключей: Transform
        public void Test_Conflict_Transform() {
            var stream = CreateStream("A1,10\nA1,20");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Price).FromColumn(1)
                .OnConflict(x => x.Article).UpdateExisting((oldP, newP) => {
                    oldP.Price += newP.Price;
                    return oldP;
                })
                .ToList();
            Assert.Equal(30m, result[0].Price); // 10 + 20
        }

        // 13. Конфликт ключей: Fail
        public void Test_Conflict_Fail() {
            var stream = CreateStream("A1,Первый\nA1,Второй");
            Assert.Throws<Exception>(() => {
                TableReader.For<Product>().FromCsv(stream)
                    .Map(x => x.Article).FromColumn(0)
                    .OnConflict(x => x.Article).Fail()
                    .ToList();
            });
        }

        // 14. Обработка пустого потока
        public void Test_EmptyStream() {
            var stream = CreateStream("");
            var result = TableReader.For<Product>().FromCsv(stream).ToList();
            Assert.Equal(0, result.Count);
        }

        // 15. Обработка пробелов вокруг значений
        public void Test_TrimValues() {
            var stream = CreateStream("  A1  ,  Name1  ");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1)
                .ToList();
            Assert.Equal("A1", result[0].Article);
            Assert.Equal("Name1", result[0].Name);
        }

        // 16. Ошибка конвертации (строка вместо числа)
        public void Test_ConversionError_Skip() {
            var stream = CreateStream("A1,НеЦена\nA2,100");
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Price).FromColumn(1)
                .OnErrors().SkipInvalidRows()
                .ToList();
            Assert.Equal(1, result.Count); // Осталась только вторая
        }

        // 17. Стратегия StopOnFirstError (должна прочитать только 1 строку)
        public void Test_StopOnFirstError() {
            var stream = CreateStream("A1,\nA2,Name2\nA3,Name3"); // Первая строка с ошибкой
            var result = TableReader.For<Product>().FromCsv(stream)
                .Map(x => x.Article).FromColumn(0)
                .Map(x => x.Name).FromColumn(1).Required()
                .OnErrors().StopOnFirstError()
                .ToList();
            Assert.Equal(0, result.Count); // Даже вторая не прочиталась
        }
    }

    // ==========================================
    // 5. ЗАПУСК ТЕСТОВ
    // ==========================================
    class Program
    {
        static void Main()
        {
            var tests = new TableReaderTests();
            int passed = 0;
            int failed = 0;

            // Список всех тестов
            Action[] testMethods = {
                tests.Test_BasicRead,
                tests.Test_WithHeader,
                tests.Test_CustomDelimiter,
                tests.Test_DefaultValue,
                tests.Test_CustomConvert,
                tests.Test_Required_Skip,
                tests.Test_Required_Throw,
                tests.Test_Validation_Success,
                tests.Test_Validation_Skip,
                tests.Test_Conflict_SkipExisting,
                tests.Test_Conflict_UpdateExisting,
                tests.Test_Conflict_Transform,
                tests.Test_Conflict_Fail,
                tests.Test_EmptyStream,
                tests.Test_TrimValues,
                tests.Test_ConversionError_Skip,
                tests.Test_StopOnFirstError
            };

            string[] testNames = {
                "1. Базовое чтение", "2. Чтение с заголовками", "3. Кастомный разделитель",
                "4. Значение по умолчанию", "5. Кастомная конвертация", "6. Required (Skip)",
                "7. Required (Throw)", "8. Валидация (Успех)", "9. Валидация (Skip)",
                "10. Конфликт SkipExisting", "11. Конфликт UpdateExisting", "12. Конфликт Transform",
                "13. Конфликт Fail", "14. Пустой поток", "15. Trim пробелов",
                "16. Ошибка конвертации (Skip)", "17. StopOnFirstError"
            };

            Console.WriteLine("=== ЗАПУСК ТЕСТОВ TABLEREADER ===\n");

            for (int i = 0; i < testMethods.Length; i++)
            {
                try
                {
                    testMethods[i]();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[PASS] {testNames[i]}");
                    passed++;
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[FAIL] {testNames[i]} -> {ex.Message}");
                    failed++;
                }
                finally
                {
                    Console.ResetColor();
                }
            }

            Console.WriteLine($"\nИтог: Пройдено {passed}, Провалено {failed} из {testMethods.Length}");
        }
    }
}