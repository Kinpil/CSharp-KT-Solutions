using System;

namespace KT1
{
    // Класс комплексного числа
    public class Complex
    {
        private double _real;
        private double _imaginary;

        public Complex(double real, double imaginary)
        {
            _real = real;
            _imaginary = imaginary;
        }

        // Оператор сложения
        public static Complex operator +(Complex c1, Complex c2)
        {
            return new Complex(c1._real + c2._real, c1._imaginary + c2._imaginary);
        }

        // Оператор вычитания
        public static Complex operator -(Complex c1, Complex c2)
        {
            return new Complex(c1._real - c2._real, c1._imaginary - c2._imaginary);
        }

        // Оператор умножения
        public static Complex operator *(Complex c1, Complex c2)
        {
            double realPart = c1._real * c2._real - c1._imaginary * c2._imaginary;
            double imaginaryPart = c1._real * c2._imaginary + c1._imaginary * c2._real;
            return new Complex(realPart, imaginaryPart);
        }

        // Оператор деления
        public static Complex operator /(Complex c1, Complex c2)
        {
            double denominator = c2._real * c2._real + c2._imaginary * c2._imaginary;
            if (denominator == 0)
                throw new DivideByZeroException("Деление на ноль невозможно.");

            double realPart = (c1._real * c2._real + c1._imaginary * c2._imaginary) / denominator;
            double imaginaryPart = (c1._imaginary * c2._real - c1._real * c2._imaginary) / denominator;
            return new Complex(realPart, imaginaryPart);
        }

        // Оператор равенства
        public static bool operator ==(Complex c1, Complex c2)
        {
            if (ReferenceEquals(c1, c2)) return true;
            if (ReferenceEquals(c1, null) || ReferenceEquals(c2, null)) return false;
            return c1._real == c2._real && c1._imaginary == c2._imaginary;
        }

        // Оператор неравенства
        public static bool operator !=(Complex c1, Complex c2)
        {
            return !(c1 == c2);
        }

        // Переопределение ToString
        public override string ToString()
        {
            if (_imaginary >= 0)
                return $"{_real} + {_imaginary}i";
            else
                return $"{_real} - {Math.Abs(_imaginary)}i";
        }

        // Правило хорошего тона при перегрузке == 
        public override bool Equals(object? obj)
        {
            if (obj is Complex other) return this == other;
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_real, _imaginary);
        }
    }

    // Класс для проверки
    class Program
    {
        static void Main()
        {
            Complex num1 = new Complex(5, 7);
            Complex num2 = new Complex(2, 3);

            Console.WriteLine($"num1 = {num1}"); 
            Console.WriteLine($"num2 = {num2}"); 
            Console.WriteLine($"Сложение: {num1 + num2}"); 
            Console.WriteLine($"Вычитание: {num1 - num2}");
            Console.WriteLine($"Умножение: {num1 * num2}");
            Console.WriteLine($"Деление: {num1 / num2}");
            
            Console.WriteLine($"num1 == num2: {num1 == num2}");
            Console.WriteLine($"num1 != num2: {num1 != num2}");
        }
    }
}