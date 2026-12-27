namespace GrommetPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Globalization;
    using System.Windows.Forms;
    using GrommetPlugin.Model;
    using GrommetPlugin.Wrapper;

    /// <summary>
    /// Главное окно плагина «Заглушка для проводов в столешнице».
    /// </summary>
    public partial class MainForm : Form
    {
        /// <summary>
        /// Модель геометрических параметров и их валидации.
        /// </summary>
        private readonly GrommetParameters _parameters;

        /// <summary>
        /// Строитель трёхмерной модели заглушки в КОМПАС-3D.
        /// </summary>
        private readonly GrommetBuilder _builder;

        /// <summary>
        /// Словарь соответствия типов параметров и текстовых полей формы.
        /// </summary>
        private readonly Dictionary<ParameterType, TextBox>
            _parameterTextBoxes;

        /// <summary>
        /// Словарь соответствия типов параметров и меток диапазонов.
        /// </summary>
        private readonly Dictionary<ParameterType, Label> _rangeLabels;

        /// <summary>
        /// Флаг блокировки повторного срабатывания событий при обновлении.
        /// </summary>
        private bool _isUpdatingFields;

        /// <summary>
        /// Инициализирует главное окно, модель параметров и строитель.
        /// </summary>
        public MainForm()
        {
            _parameters = new GrommetParameters();
            _builder = new GrommetBuilder();
            _parameterTextBoxes = new Dictionary<ParameterType, TextBox>();
            _rangeLabels = new Dictionary<ParameterType, Label>();

            InitializeComponent();
            InitializeLayout();
            SyncControlsFromParameters();
            UpdateOptionalControlsVisibility();
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        /// <summary>
        /// Группирует сообщения об ошибках по типам для панели предупреждений.
        /// </summary>
        /// <param name="result">Результат комплексной проверки.</param>
        /// <returns>Список отформатированных строк предупреждений.</returns>
        private static List<string> FormatValidationLines(
            ValidationResult result)
        {
            var lines = new List<string>();

            IReadOnlyList<string> type1 = result.GetMessagesByType(
                ValidationErrorType.EmptyOrInvalidFormat);
            IReadOnlyList<string> type2 = result.GetMessagesByType(
                ValidationErrorType.OutOfRange);
            IReadOnlyList<string> type3 = result.GetMessagesByType(
                ValidationErrorType.DependencyViolation);

            if (type1.Count > 0)
            {
                lines.Add(
                    "Ошибка типа 1 (Пустое поле / неверный формат): " +
                    string.Join(", ", type1));
            }

            if (type2.Count > 0)
            {
                lines.Add(
                    "Ошибка типа 2 (Выход за предел): " +
                    string.Join("; ", type2));
            }

            if (type3.Count > 0)
            {
                lines.Add(
                    "Ошибка типа 3 (Нарушение зависимости): " +
                    string.Join("; ", type3));
            }

            return lines;
        }

        /// <summary>
        /// Преобразует текст поля ввода в конечное число или null.
        /// </summary>
        /// <param name="text">Содержимое текстового поля.</param>
        /// <returns>Распознанное конечное число либо null.</returns>
        private static double? ParseParameterValue(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string normalized = text.Replace(',', '.').Trim();
            const NumberStyles style =
                NumberStyles.AllowLeadingSign
                | NumberStyles.AllowDecimalPoint;

            if (double.TryParse(
                normalized,
                style,
                CultureInfo.InvariantCulture,
                out double value)
                && !double.IsNaN(value)
                && !double.IsInfinity(value))
            {
                return value;
            }

            return null;
        }

        /// <summary>
        /// Обрабатывает изменение текста в поле ввода параметра.
        /// </summary>
        /// <param name="sender">Изменённое текстовое поле.</param>
        /// <param name="e">Аргументы события.</param>
        private void ParameterTextBox_TextChanged(object sender, EventArgs e)
        {
            if (_isUpdatingFields)
            {
                return;
            }

            var textBox = (TextBox)sender;
            var parameterType = (ParameterType)textBox.Tag;
            _parameters.SetParameterValue(
                parameterType,
                ParseParameterValue(textBox.Text));

            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        /// <summary>
        /// Блокирует ввод посторонних символов и повторного разделителя.
        /// </summary>
        /// <param name="sender">Текстовое поле ввода.</param>
        /// <param name="e">Аргументы нажатия клавиши.</param>
        private void ParameterTextBox_KeyPress(
            object sender,
            KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar))
            {
                return;
            }

            if (e.KeyChar == '.' || e.KeyChar == ',')
            {
                var textBox = (TextBox)sender;
                string remainingText = textBox.Text.Remove(
                    textBox.SelectionStart,
                    textBox.SelectionLength);

                if (remainingText.IndexOf('.') >= 0
                    || remainingText.IndexOf(',') >= 0)
                {
                    e.Handled = true;
                }

                return;
            }

            e.Handled = true;
        }

        /// <summary>
        /// Обрабатывает переключение типа конструкции заглушки.
        /// </summary>
        /// <param name="sender">Выпадающий список типов.</param>
        /// <param name="e">Аргументы события.</param>
        private void TypeComboBox_SelectedIndexChanged(
            object sender,
            EventArgs e)
        {
            if (_isUpdatingFields || _typeComboBox.SelectedIndex < 0)
            {
                return;
            }

            _parameters.Type = (GrommetType)_typeComboBox.SelectedIndex;
            UpdateOptionalControlsVisibility();
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        /// <summary>
        /// Обрабатывает включение или отключение скругления кромки фланца.
        /// </summary>
        /// <param name="sender">Флажок скругления.</param>
        /// <param name="e">Аргументы события.</param>
        private void FilletCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (_isUpdatingFields)
            {
                return;
            }

            _parameters.IsFilletEnabled = _filletCheckBox.Checked;
            UpdateOptionalControlsVisibility();
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        /// <summary>
        /// Запускает повторную проверку и построение модели в КОМПАС-3D.
        /// </summary>
        /// <param name="sender">Кнопка «Построить».</param>
        /// <param name="e">Аргументы события.</param>
        private void BuildButton_Click(object sender, EventArgs e)
        {
            ValidationResult result = _parameters.Validate();
            if (!result.IsValid)
            {
                ValidateAndHighlight();
                return;
            }

            try
            {
                _buildButton.Enabled = false;
                Cursor = Cursors.WaitCursor;
                _builder.Build(_parameters);

                _warningsGroupBox.BackColor = Color.FromArgb(235, 247, 238);
                _warningLabel.ForeColor = Color.DarkGreen;
                _warningLabel.Text =
                    "Модель успешно построена в КОМПАС-3D.";
            }
            catch (Exception exception)
            {
                _warningsGroupBox.BackColor = Color.FromArgb(253, 237, 237);
                _warningLabel.ForeColor = Color.DarkRed;
                _warningLabel.Text =
                    $"Ошибка построения: {exception.Message}";
            }
            finally
            {
                Cursor = Cursors.Default;
                _buildButton.Enabled = _parameters.IsValid;
            }
        }

        /// <summary>
        /// Сбрасывает все параметры и интерфейс к значениям по умолчанию.
        /// </summary>
        /// <param name="sender">Кнопка «Сбросить».</param>
        /// <param name="e">Аргументы события.</param>
        private void ResetButton_Click(object sender, EventArgs e)
        {
            _parameters.ResetAll();
            SyncControlsFromParameters();
            UpdateOptionalControlsVisibility();
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        /// <summary>
        /// Заполняет элементы формы значениями из модели параметров.
        /// </summary>
        private void SyncControlsFromParameters()
        {
            _isUpdatingFields = true;
            try
            {
                foreach (KeyValuePair<ParameterType, TextBox> pair in
                    _parameterTextBoxes)
                {
                    double? value = _parameters.GetParameter(pair.Key).Value;
                    pair.Value.Text = value.HasValue
                        ? value.Value.ToString(
                            "0.##",
                            CultureInfo.InvariantCulture)
                        : string.Empty;
                }

                _typeComboBox.SelectedIndex = (int)_parameters.Type;
                _filletCheckBox.Checked = _parameters.IsFilletEnabled;
            }
            finally
            {
                _isUpdatingFields = false;
            }
        }

        /// <summary>
        /// Управляет видимостью и доступностью полей дополнительных опций.
        /// </summary>
        private void UpdateOptionalControlsVisibility()
        {
            _standardTypeHintLabel.Visible =
                _parameters.Type == GrommetType.Standard;
            _sectorAnglePanel.Visible =
                _parameters.Type == GrommetType.SwivelCover;
            _brushSlotPanel.Visible =
                _parameters.Type == GrommetType.BrushEntry;
            _parameterTextBoxes[ParameterType.FlangeFilletRadius].Enabled =
                _parameters.IsFilletEnabled;
        }

        /// <summary>
        /// Обновляет отображаемые динамические диапазоны всех параметров.
        /// </summary>
        private void UpdateDynamicRanges()
        {
            CultureInfo culture = CultureInfo.InvariantCulture;

            string minD1 = _parameters.MinFlangeDiameter
                .ToString("0.##", culture);
            string minD2 = _parameters.MinSeatDiameter
                .ToString("0.##", culture);
            string maxD2 = _parameters.MaxSeatDiameter
                .ToString("0.##", culture);
            string minD = _parameters.MinCableHoleDiameter
                .ToString("0.##", culture);
            string maxD = _parameters.MaxCableHoleDiameter
                .ToString("0.##", culture);
            string minH = _parameters.MinFlangeThickness
                .ToString("0.##", culture);
            string maxB = _parameters.MaxBrushSlotWidth
                .ToString("0.##", culture);
            string maxR = _parameters.MaxFilletRadius
                .ToString("0.##", culture);

            _rangeLabels[ParameterType.FlangeDiameter].Text =
                $"от {minD1} до 100 мм";
            _rangeLabels[ParameterType.SeatDiameter].Text =
                _parameters.MinSeatDiameter <= _parameters.MaxSeatDiameter
                    ? $"от {minD2} до {maxD2} мм"
                    : $"нет ({minD2} > {maxD2})";
            _rangeLabels[ParameterType.CableHoleDiameter].Text =
                _parameters.MinCableHoleDiameter
                <= _parameters.MaxCableHoleDiameter
                    ? $"от {minD} до {maxD} мм"
                    : $"нет ({minD} > {maxD})";
            _rangeLabels[ParameterType.TotalHeight].Text =
                "от 12 до 35 мм";
            _rangeLabels[ParameterType.FlangeThickness].Text =
                $"от {minH} до 5 мм";
            _rangeLabels[ParameterType.SectorAngle].Text =
                "от 30 до 180°";
            _rangeLabels[ParameterType.BrushSlotWidth].Text =
                $"от 6 до {maxB} мм";
            _rangeLabels[ParameterType.FlangeFilletRadius].Text =
                $"от 0.5 до {maxR} мм";
        }

        /// <summary>
        /// Проверяет параметры, подсвечивает ошибки и управляет кнопкой.
        /// </summary>
        private void ValidateAndHighlight()
        {
            ValidationResult result = _parameters.Validate();

            foreach (ParameterType parameterType in _parameterTextBoxes.Keys)
            {
                bool isError = _parameters.IsParameterActive(parameterType)
                    && result.HasErrorFor(parameterType);
                SetFieldError(parameterType, isError);
            }

            List<string> displayLines = FormatValidationLines(result);

            if (displayLines.Count > 0)
            {
                _warningsGroupBox.BackColor = Color.FromArgb(253, 237, 237);
                _warningLabel.ForeColor = Color.DarkRed;
                _warningLabel.Text = string.Join("\n", displayLines);
                _buildButton.Enabled = false;
            }
            else
            {
                _warningsGroupBox.BackColor = Color.FromArgb(235, 247, 238);
                _warningLabel.ForeColor = Color.DarkGreen;
                _warningLabel.Text =
                    "Параметры корректны. " +
                    "Модель готова к построению в КОМПАС-3D.";
                _buildButton.Enabled = true;
            }
        }

        /// <summary>
        /// Изменяет цвет фона поля ввода в зависимости от наличия ошибки.
        /// </summary>
        /// <param name="parameterType">Тип параметра поля.</param>
        /// <param name="isError">Признак ошибки для данного поля.</param>
        private void SetFieldError(ParameterType parameterType, bool isError)
        {
            TextBox textBox = _parameterTextBoxes[parameterType];
            if (!textBox.Enabled)
            {
                textBox.BackColor = SystemColors.Control;
                return;
            }

            textBox.BackColor = isError ? Color.MistyRose : Color.White;
        }
    }
}
