namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;

    [TestFixture]
    public class ValidationErrorTests
    {
        [TestCase(
            TestName = "Конструктор: сохраняет тип, текст и параметры")]
        public void Constructor_ValidArguments_SetsAllProperties()
        {
            var error = new ValidationError(
                ValidationErrorType.DependencyViolation,
                "Нарушение зависимости",
                ParameterType.FlangeDiameter,
                ParameterType.SeatDiameter);

            Assert.Multiple(() =>
            {
                Assert.That(
                    error.ErrorType,
                    Is.EqualTo(ValidationErrorType.DependencyViolation));
                Assert.That(
                    error.Message,
                    Is.EqualTo("Нарушение зависимости"));
                Assert.That(error.AffectedParameters, Is.EqualTo(new[]
                {
                    ParameterType.FlangeDiameter,
                    ParameterType.SeatDiameter
                }));
            });
        }

        [TestCase(null, TestName = "Конструктор: сообщение равно null")]
        [TestCase("", TestName = "Конструктор: пустое сообщение")]
        [TestCase("   ", TestName = "Конструктор: пробельное сообщение")]
        public void Constructor_InvalidMessage_ThrowsArgumentException(
            string message)
        {
            Assert.Throws<ArgumentException>(() => new ValidationError(
                ValidationErrorType.OutOfRange,
                message,
                ParameterType.TotalHeight));
        }

        [TestCase(
            TestName = "Конструктор: отсутствие параметров кидает исключение")]
        public void Constructor_NullOrEmptyParameters_ThrowsArgumentException()
        {
            Assert.Multiple(() =>
            {
                Assert.Throws<ArgumentException>(() => new ValidationError(
                    ValidationErrorType.OutOfRange,
                    "Ошибка",
                    null));
                Assert.Throws<ArgumentException>(() => new ValidationError(
                    ValidationErrorType.OutOfRange,
                    "Ошибка"));
            });
        }
    }
}
