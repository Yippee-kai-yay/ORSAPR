namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public class ParameterTests
    {
        [TestCase(
            TestName = "Конструктор: валидные границы задают свойства")]
        public void Constructor_ValidArguments_SetsPropertiesAndDefaultValue()
        {
            var parameter = new Parameter(10.0, 50.0, 25.0);

            Assert.Multiple(() =>
            {
                Assert.That(parameter.MinValue, Is.EqualTo(10.0));
                Assert.That(parameter.MaxValue, Is.EqualTo(50.0));
                Assert.That(parameter.DefaultValue, Is.EqualTo(25.0));
                Assert.That(parameter.Value, Is.EqualTo(25.0));
                Assert.That(parameter.IsInRange, Is.True);
            });
        }

        [TestCase(
            TestName = "Конструктор: min больше max выбрасывает исключение")]
        public void Constructor_MinGreaterThanMax_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(
                () => new Parameter(50.0, 10.0, 25.0));
        }

        [TestCase(
            double.NaN,
            100.0,
            70.0,
            TestName = "Конструктор: minValue = NaN")]
        [TestCase(
            double.NegativeInfinity,
            100.0,
            70.0,
            TestName = "Конструктор: minValue = -Infinity")]
        [TestCase(
            double.PositiveInfinity,
            100.0,
            70.0,
            TestName = "Конструктор: minValue = +Infinity")]
        [TestCase(
            50.0,
            double.NaN,
            70.0,
            TestName = "Конструктор: maxValue = NaN")]
        [TestCase(
            50.0,
            double.PositiveInfinity,
            70.0,
            TestName = "Конструктор: maxValue = +Infinity")]
        [TestCase(
            50.0,
            double.NegativeInfinity,
            70.0,
            TestName = "Конструктор: maxValue = -Infinity")]
        [TestCase(
            50.0,
            100.0,
            double.NaN,
            TestName = "Конструктор: defaultValue = NaN")]
        [TestCase(
            50.0,
            100.0,
            double.PositiveInfinity,
            TestName = "Конструктор: defaultValue = +Infinity")]
        [TestCase(
            50.0,
            100.0,
            double.NegativeInfinity,
            TestName = "Конструктор: defaultValue = -Infinity")]
        public void Constructor_NonFiniteArguments_ThrowsArgumentException(
            double min,
            double max,
            double def)
        {
            Assert.Throws<ArgumentException>(
                () => new Parameter(min, max, def));
        }

        [TestCase(
            9.99,
            TestName = "Конструктор: defaultValue ниже нижней границы")]
        [TestCase(
            50.01,
            TestName = "Конструктор: defaultValue выше верхней границы")]
        public void Constructor_DefaultOutOfRange_ThrowsOutOfRangeException(
            double defaultValue)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new Parameter(10.0, 50.0, defaultValue));
        }

        [TestCase(
            double.NaN,
            TestName = "Сеттер Value: NaN выбрасывает ArgumentException")]
        [TestCase(
            double.PositiveInfinity,
            TestName = "Сеттер Value: +Infinity выбрасывает исключение")]
        [TestCase(
            double.NegativeInfinity,
            TestName = "Сеттер Value: -Infinity выбрасывает исключение")]
        public void Value_NonFiniteValues_ThrowsArgumentException(
            double invalidValue)
        {
            var parameter = new Parameter(50.0, 100.0, 70.0);

            Assert.Throws<ArgumentException>(
                () => parameter.Value = invalidValue);
        }

        [TestCase(null, false, TestName = "IsInRange: пустое значение")]
        [TestCase(49.99, false, TestName = "IsInRange: ниже минимума")]
        [TestCase(50.0, true, TestName = "IsInRange: нижняя граница")]
        [TestCase(75.0, true, TestName = "IsInRange: внутри диапазона")]
        [TestCase(100.0, true, TestName = "IsInRange: верхняя граница")]
        [TestCase(100.01, false, TestName = "IsInRange: выше максимума")]
        public void IsInRange_VariousValues_ReturnsExpected(
            double? value,
            bool expected)
        {
            var parameter = new Parameter(50.0, 100.0, 70.0)
            {
                Value = value
            };

            Assert.That(parameter.IsInRange, Is.EqualTo(expected));
        }

        [TestCase(TestName = "Reset: восстанавливает значение по умолчанию")]
        public void Reset_AfterModification_RestoresDefaultValue()
        {
            var parameter = new Parameter(50.0, 100.0, 70.0)
            {
                Value = null
            };

            parameter.Reset();

            Assert.That(parameter.Value, Is.EqualTo(70.0));
        }
    }
}
