namespace GrommetPlugin.Model.Tests
{
    using NUnit.Framework;

    //TODO: В модульных тестах не надо ставить XML комментарии, т.к. его части отдельно не вызываются, комментарии ставятся только к общим вызываемым частям (константам, например). Для самих тестов достаточно TestName.
    /// <summary>
    /// Модульные тесты класса <see cref="ValidationResult"/>.
    /// </summary>
    [TestFixture]
    public class ValidationResultTests
    {
        /// <summary>
        /// Проверяет начальное состояние нового результата валидации.
        /// </summary>
        [Test]
        public void NewResult_IsValidAndHasNoErrors()
        {
            var result = new ValidationResult();

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.Errors, Is.Empty);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeDiameter),
                    Is.False);
                Assert.That(
                    result.GetMessagesByType(ValidationErrorType.OutOfRange),
                    Is.Empty);
            });
        }

        /// <summary>
        /// Проверяет регистрацию, поиск по параметру и фильтрацию ошибок по типам.
        /// </summary>
        [Test]
        public void AddError_MultipleTypes_FiltersByParameterAndErrorType()
        {
            var result = new ValidationResult();
            result.AddError(
                ValidationErrorType.EmptyOrInvalidFormat,
                "H",
                ParameterType.TotalHeight);
            result.AddError(
                ValidationErrorType.DependencyViolation,
                "D2 > D1 - 8",
                ParameterType.FlangeDiameter,
                ParameterType.SeatDiameter);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.Errors.Count, Is.EqualTo(2));
                Assert.That(
                    result.HasErrorFor(ParameterType.TotalHeight),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.SeatDiameter),
                    Is.True);
                Assert.That(
                    result.HasErrorFor(ParameterType.FlangeThickness),
                    Is.False);
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.EmptyOrInvalidFormat),
                    Is.EqualTo(new[] { "H" }));
                Assert.That(
                    result.GetMessagesByType(
                        ValidationErrorType.DependencyViolation),
                    Is.EqualTo(new[] { "D2 > D1 - 8" }));
                Assert.That(
                    result.GetMessagesByType(ValidationErrorType.OutOfRange),
                    Is.Empty);
            });
        }
    }
}
