namespace GrommetPlugin.Model
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Описание отдельной ошибки валидации параметров.
    /// </summary>
    public class ValidationError
    {
        /// <summary>
        /// Внутренний список параметров, к которым относится ошибка.
        /// </summary>
        private readonly List<ParameterType> _affectedParameters;

        /// <summary>
        /// Создаёт объект ошибки валидации для указанных параметров.
        /// </summary>
        /// <param name="errorType">Тип (уровень) ошибки валидации.</param>
        /// <param name="message">
        /// Текстовое описание обнаруженной ошибки.
        /// </param>
        /// <param name="affectedParameters">
        /// Список затронутых параметров.
        /// </param>
        public ValidationError(
            ValidationErrorType errorType,
            string message,
            params ParameterType[] affectedParameters)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(
                    "Текст ошибки не может быть пустым.",
                    nameof(message));
            }

            if (affectedParameters == null || affectedParameters.Length == 0)
            {
                throw new ArgumentException(
                    "Необходимо указать хотя бы один затронутый параметр.",
                    nameof(affectedParameters));
            }

            ErrorType = errorType;
            Message = message;
            _affectedParameters = new List<ParameterType>(affectedParameters);
        }

        /// <summary>
        /// Список параметров, связанных с данной ошибкой (для подсветки).
        /// </summary>
        public IReadOnlyList<ParameterType> AffectedParameters =>
            _affectedParameters;

        /// <summary>
        /// Тип (уровень) ошибки валидации.
        /// </summary>
        public ValidationErrorType ErrorType { get; }

        /// <summary>
        /// Текстовое описание обнаруженной ошибки.
        /// </summary>
        public string Message { get; }
    }
}
