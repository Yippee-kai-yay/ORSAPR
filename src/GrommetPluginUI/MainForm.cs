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
        //TODO: XML-comments
        private readonly GrommetParameters _parameters;
        private readonly GrommetBuilder _builder;
        private readonly Dictionary<ParameterType, TextBox> _parameterTextBoxes;
        private readonly Dictionary<ParameterType, Label> _rangeLabels;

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
            SyncTextBoxesFromParameters();
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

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

        private static double? ParseParameterValue(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string normalized = text.Replace(',', '.').Trim();
            const NumberStyles style =
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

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

        private void ParameterTextBox_TextChanged(object sender, EventArgs e)
        {
            if (_isUpdatingFields)
            {
                return;
            }

            var textBox = (TextBox)sender;
            var parameterType = (ParameterType)textBox.Tag;
            _parameters.GetParameter(parameterType).Value =
                ParseParameterValue(textBox.Text);

            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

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

        private void ResetButton_Click(object sender, EventArgs e)
        {
            _parameters.ResetAll();
            SyncTextBoxesFromParameters();
            _typeComboBox.SelectedIndex = 0;
            UpdateDynamicRanges();
            ValidateAndHighlight();
        }

        private void SyncTextBoxesFromParameters()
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
            }
            finally
            {
                _isUpdatingFields = false;
            }
        }

        private void UpdateDynamicRanges()
        {
            CultureInfo culture = CultureInfo.InvariantCulture;

            string minD1 = _parameters.MinFlangeDiameter
                .ToString("0.##", culture);
            string minD2 = _parameters.MinSeatDiameter
                .ToString("0.##", culture);
            string maxD2 = _parameters.MaxSeatDiameter
                .ToString("0.##", culture);
            string maxD = _parameters.MaxCableHoleDiameter
                .ToString("0.##", culture);

            _rangeLabels[ParameterType.FlangeDiameter].Text =
                $"от {minD1} до 100 мм";
            _rangeLabels[ParameterType.SeatDiameter].Text =
                _parameters.MinSeatDiameter <= _parameters.MaxSeatDiameter
                    ? $"от {minD2} до {maxD2} мм"
                    : $"нет ({minD2} > {maxD2})";
            _rangeLabels[ParameterType.CableHoleDiameter].Text =
                $"от 15 до {maxD} мм";
            _rangeLabels[ParameterType.TotalHeight].Text =
                "от 12 до 35 мм";
            _rangeLabels[ParameterType.FlangeThickness].Text =
                "от 1.5 до 5 мм";
        }

        private void ValidateAndHighlight()
        {
            ValidationResult result = _parameters.Validate();

            foreach (ParameterType parameterType in _parameterTextBoxes.Keys)
            {
                SetFieldError(parameterType, result.HasErrorFor(parameterType));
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

        private void SetFieldError(ParameterType parameterType, bool isError)
        {
            _parameterTextBoxes[parameterType].BackColor =
                isError ? Color.MistyRose : Color.White;
        }
    }
}
