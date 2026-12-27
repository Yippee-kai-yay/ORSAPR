namespace GrommetPlugin.Model
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Результат комплексной трёхуровневой проверки параметров заглушки.
    /// </summary>
    public class ValidationResult
    {
        /// <summary>
        /// Внутренний список зарегистрированных ошибок валидации.
        /// </summary>
        private readonly List<ValidationError> _errors =
            new List<ValidationError>();

        /// <summary>
        /// Список всех обнаруженных ошибок валидации.
        /// </summary>
        public IReadOnlyList<ValidationError> Errors => _errors;

        /// <summary>
        /// Возвращает true, если ошибок не обнаружено.
        /// </summary>
        public bool IsValid => _errors.Count == 0;

        /// <summary>
        /// Регистрирует новую ошибку в результате проверки.
        /// </summary>
        /// <param name="errorType">Тип (уровень) ошибки валидации.</param>
        /// <param name="message">
        /// Текстовое описание обнаруженной ошибки.
        /// </param>
        /// <param name="affectedParameters">
        /// Список затронутых параметров.
        /// </param>
        public void AddError(
            ValidationErrorType errorType,
            string message,
            params ParameterType[] affectedParameters)
        {
            _errors.Add(
                new ValidationError(errorType, message, affectedParameters));
        }

        /// <summary>
        /// Проверяет, затрагивает ли хотя бы одна ошибка указанный параметр.
        /// </summary>
        /// <param name="parameterType">Проверяемый параметр.</param>
        /// <returns>
        /// <c>true</c>, если для параметра есть хотя бы одна ошибка.
        /// </returns>
        public bool HasErrorFor(ParameterType parameterType)
        {
            return _errors.Any(
                error => error.AffectedParameters.Contains(parameterType));
        }

        /// <summary>
        /// Возвращает тексты ошибок указанного типа для вывода в интерфейсе.
        /// </summary>
        /// <param name="errorType">Фильтруемый тип ошибки.</param>
        /// <returns>Список сообщений об ошибках указанного типа.</returns>
        public IReadOnlyList<string> GetMessagesByType(
            ValidationErrorType errorType)
        {
            return _errors
                .Where(error => error.ErrorType == errorType)
                .Select(error => error.Message)
                .ToList();
        }
    }
}
