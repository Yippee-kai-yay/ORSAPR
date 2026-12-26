namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;


    /// <summary>
    /// Модульные тесты класса <see cref="Parameter"/>.
    /// </summary>
    [TestFixture]
    public class ParameterTests
    {
        /// <summary>
        /// Проверяет корректную инициализацию границ и значения по умолчанию.
        /// </summary>
        [Test]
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

        /// <summary>
        /// Проверяет выброс исключения, если минимум превышает максимум.
        /// </summary>
        [Test]
        public void Constructor_MinGreaterThanMax_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(
                () => new Parameter(50.0, 10.0, 25.0));
        }

        /// <summary>
        /// Проверяет выброс исключения при нечисловых или бесконечных аргументах.
        /// </summary>
        /// <param name="min">Нижняя граница.</param>
        /// <param name="max">Верхняя граница.</param>
        /// <param name="def">Значение по умолчанию.</param>
        [TestCase(double.NaN, 100.0, 70.0)]
        [TestCase(double.NegativeInfinity, 100.0, 70.0)]
        [TestCase(double.PositiveInfinity, 100.0, 70.0)]
        [TestCase(50.0, double.NaN, 70.0)]
        [TestCase(50.0, double.PositiveInfinity, 70.0)]
        [TestCase(50.0, double.NegativeInfinity, 70.0)]
        [TestCase(50.0, 100.0, double.NaN)]
        [TestCase(50.0, 100.0, double.PositiveInfinity)]
        [TestCase(50.0, 100.0, double.NegativeInfinity)]
        public void Constructor_NonFiniteArguments_ThrowsArgumentException(
            double min,
            double max,
            double def)
        {
            Assert.Throws<ArgumentException>(() => new Parameter(min, max, def));
        }

        /// <summary>
        /// Проверяет выброс исключения, если значение по умолчанию вне диапазона.
        /// </summary>
        /// <param name="defaultValue">Некорректное значение по умолчанию.</param>
        [TestCase(9.99)]
        [TestCase(50.01)]
        public void Constructor_DefaultOutOfRange_ThrowsArgumentOutOfRangeException(
            double defaultValue)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new Parameter(10.0, 50.0, defaultValue));
        }

        /// <summary>
        /// Проверяет вычисление свойства <see cref="Parameter.IsInRange"/>.
        /// </summary>
        /// <param name="value">Тестируемое значение параметра.</param>
        /// <param name="expected">Ожидаемый результат проверки.</param>
        [TestCase(null, false)]
        [TestCase(double.NaN, false)]
        [TestCase(double.PositiveInfinity, false)]
        [TestCase(double.NegativeInfinity, false)]
        [TestCase(49.99, false)]
        [TestCase(50.0, true)]
        [TestCase(75.0, true)]
        [TestCase(100.0, true)]
        [TestCase(100.01, false)]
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

        /// <summary>
        /// Проверяет сброс к значению по умолчанию методом <see cref="Parameter.Reset"/>.
        /// </summary>
        [Test]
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
