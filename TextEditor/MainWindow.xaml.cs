using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace TextEditor
{
    /// <summary>
    /// Логика главного окна текстового редактора.
    /// </summary>
    public partial class MainWindow : Window
    {
        // Путь к текущему открытому файлу (null = новый документ)
        private string? _currentFilePath = null;

        // Флаг несохранённых изменений
        private bool _isModified = false;

        // Флаг: игнорировать событие SelectionChanged при программной инициализации
        private bool _suppressComboEvents = true;

        // ──────────────────────────────────────────────
        // Инициализация
        // ──────────────────────────────────────────────
        public MainWindow()
        {
            InitializeComponent();
            InitializeFontFamilyCombo();
            InitializeFontSizeCombo();
            _suppressComboEvents = false;
            UpdateTitle();
        }

        /// <summary>Заполнить ComboBox шрифтами, установить Helvetica (или Arial) по умолчанию.</summary>
        private void InitializeFontFamilyCombo()
        {
            string[] fonts =
            {
                "Arial", "Calibri", "Cambria", "Comic Sans MS", "Consolas",
                "Courier New", "Georgia", "Helvetica", "Segoe UI",
                "Tahoma", "Times New Roman", "Trebuchet MS", "Verdana"
            };

            foreach (var f in fonts)
                FontFamilyCombo.Items.Add(f);

            // Выбираем Helvetica, если доступен, иначе Arial
            FontFamilyCombo.SelectedItem =
                FontFamilyCombo.Items.Contains("Helvetica") ? "Helvetica" : "Arial";
        }

        /// <summary>Заполнить ComboBox размерами, установить 16 по умолчанию.</summary>
        private void InitializeFontSizeCombo()
        {
            int[] sizes = { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 28, 32, 36, 48, 72 };
            foreach (var s in sizes)
                FontSizeCombo.Items.Add($"{s} пт");

            FontSizeCombo.SelectedItem = "16 пт";
        }

        // ──────────────────────────────────────────────
        // События ComboBox (шрифт и размер)
        // ──────────────────────────────────────────────
        private void FontFamilyCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressComboEvents) return;
            if (FontFamilyCombo.SelectedItem is string familyName)
                EditorBox.FontFamily = new FontFamily(familyName);
        }

        private void FontSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressComboEvents) return;
            if (FontSizeCombo.SelectedItem is string sizeStr)
            {
                // Парсим "16 пт" → 16
                string digits = sizeStr.Replace(" пт", "").Trim();
                if (double.TryParse(digits, out double size))
                    EditorBox.FontSize = size;
            }
        }

        // ──────────────────────────────────────────────
        // Отслеживание изменений текста
        // ──────────────────────────────────────────────
        private void EditorBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _isModified = true;
            UpdateTitle();
            UpdateStatusBar();
        }

        // ──────────────────────────────────────────────
        // Кнопка «Сохранить»
        // ──────────────────────────────────────────────
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            SaveFile();
        }

        private bool SaveFile()
        {
            // Если файл уже открыт — сохраняем в него; иначе показываем диалог
            if (_currentFilePath != null)
            {
                WriteFile(_currentFilePath);
                return true;
            }
            return SaveFileAs();
        }

        private bool SaveFileAs()
        {
            var dialog = new SaveFileDialog
            {
                Title = "Сохранить файл",
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                DefaultExt = "txt",
                FileName = "document"
            };

            if (dialog.ShowDialog() == true)
            {
                WriteFile(dialog.FileName);
                _currentFilePath = dialog.FileName;
                UpdateTitle();
                return true;
            }
            return false;
        }

        private void WriteFile(string path)
        {
            try
            {
                File.WriteAllText(path, EditorBox.Text, System.Text.Encoding.UTF8);
                _isModified = false;
                UpdateTitle();
                ShowMessage($"Файл сохранён:\n{path}", "Сохранено");
            }
            catch (Exception ex)
            {
                ShowError($"Не удалось сохранить файл:\n{ex.Message}");
            }
        }

        // ──────────────────────────────────────────────
        // Кнопка «Открыть»
        // ──────────────────────────────────────────────
        private void Open_Click(object sender, RoutedEventArgs e)
        {
            // Если есть несохранённые изменения — предупреждаем
            if (_isModified && !string.IsNullOrEmpty(EditorBox.Text))
            {
                var result = MessageBox.Show(
                    "Есть несохранённые изменения. Сохранить перед открытием?",
                    "Несохранённые изменения",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Cancel) return;
                if (result == MessageBoxResult.Yes && !SaveFile()) return;
            }

            var dialog = new OpenFileDialog
            {
                Title = "Открыть файл",
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    EditorBox.Text = File.ReadAllText(dialog.FileName, System.Text.Encoding.UTF8);
                    _currentFilePath = dialog.FileName;
                    _isModified = false;
                    UpdateTitle();
                    EditorBox.CaretIndex = 0;
                    EditorBox.ScrollToHome();
                }
                catch (Exception ex)
                {
                    ShowError($"Не удалось открыть файл:\n{ex.Message}");
                }
            }
        }

        // ──────────────────────────────────────────────
        // Кнопка «Очистить»
        // ──────────────────────────────────────────────
        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(EditorBox.Text)) return;

            var result = MessageBox.Show(
                "Очистить всё содержимое редактора?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                EditorBox.Clear();
                _currentFilePath = null;
                _isModified = false;
                UpdateTitle();
            }
        }

        // ──────────────────────────────────────────────
        // Закрытие окна — проверка несохранённых изменений
        // ──────────────────────────────────────────────
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isModified && !string.IsNullOrEmpty(EditorBox.Text))
            {
                var result = MessageBox.Show(
                    "Есть несохранённые изменения. Сохранить перед выходом?",
                    "Выход",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Cancel)
                {
                    e.Cancel = true;
                }
                else if (result == MessageBoxResult.Yes)
                {
                    if (!SaveFile())
                        e.Cancel = true; // пользователь отменил диалог сохранения
                }
            }
        }

        // ──────────────────────────────────────────────
        // Вспомогательные методы
        // ──────────────────────────────────────────────

        /// <summary>Обновить заголовок окна: имя файла + звёздочка при изменениях.</summary>
        private void UpdateTitle()
        {
            string name = _currentFilePath != null
                ? Path.GetFileName(_currentFilePath)
                : "Новый документ";

            Title = $"TextEdit — {name}{(_isModified ? " *" : "")}";
        }

        /// <summary>Обновить строку статуса: кол-во символов и строк.</summary>
        private void UpdateStatusBar()
        {
            string text = EditorBox.Text;
            int lines = string.IsNullOrEmpty(text) ? 1 : text.Split('\n').Length;
            StatusBar.Text = $"Строк: {lines}   Символов: {text.Length}";
        }

        private static void ShowMessage(string msg, string title) =>
            MessageBox.Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Information);

        private static void ShowError(string msg) =>
            MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
