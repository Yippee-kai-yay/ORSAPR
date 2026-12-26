namespace GrommetPlugin.Model.Tests
{
    using System;
    using NUnit.Framework;

    //TODO: В модульных тестах не надо ставить XML комментарии, т.к. его части отдельно не вызываются, комментарии ставятся только к общим вызываемым частям (константам, например). Для самих тестов достаточно TestName.
    /// <summary>
    /// Модульные тесты класса <see cref="ValidationError"/>.
    /// </summary>
    [TestFixture]
    public class ValidationErrorTests
    {
        /// <summary>
        /// Проверяет сохранение типа, текста и списка затронутых параметров.
        /// </summary>
        [Test]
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
                Assert.That(error.Message, Is.EqualTo("Нарушение зависимости"));
                Assert.That(error.AffectedParameters, Is.EqualTo(new[]
                {
                    ParameterType.FlangeDiameter,
                    ParameterType.SeatDiameter
                }));
            });
        }

        /// <summary>
        /// Проверяет выброс исключения при пустом или пробельном сообщении.
        /// </summary>
        /// <param name="message">Некорректное сообщение.</param>
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_InvalidMessage_ThrowsArgumentException(
            string message)
        {
            Assert.Throws<ArgumentException>(() => new ValidationError(
                ValidationErrorType.OutOfRange,
                message,
                ParameterType.TotalHeight));
        }

        /// <summary>
        /// Проверяет выброс исключения при отсутствии затронутых параметров.
        /// </summary>
        [Test]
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
