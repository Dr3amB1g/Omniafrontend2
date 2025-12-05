using System;
using System.Windows;
using System.Windows.Media;
using OMNIA.Models;
using OMNIA.Services;

namespace OMNIA.Views
{
    public partial class CategoryManagementDialog : Window
    {
        private readonly GameCategoryService _categoryService;
        private GameCategory? _selectedCategory;
        private bool _isAddMode = true;

        public bool CategoriesChanged { get; private set; }

        public CategoryManagementDialog()
        {
            InitializeComponent();
            _categoryService = GameCategoryService.Instance;
            LoadCategories();
            ColorInput.TextChanged += ColorInput_TextChanged;
        }

        private void LoadCategories()
        {
            CategoryList.ItemsSource = null;
            CategoryList.ItemsSource = _categoryService.GetAllCategories();
        }

        private void CategoryList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _selectedCategory = CategoryList.SelectedItem as GameCategory;

            if (_selectedCategory != null)
            {
                _isAddMode = false;
                NameInput.Text = _selectedCategory.Name;
                IconInput.Text = _selectedCategory.Icon;
                ColorInput.Text = _selectedCategory.Color;
                UpdateColorPreview();

                SaveButton.IsEnabled = true;
                DeleteButton.IsEnabled = true;
                AddButton.Content = "Add New";
            }
            else
            {
                ClearForm();
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isAddMode)
            {
                // Validate
                if (string.IsNullOrWhiteSpace(NameInput.Text))
                {
                    MessageBox.Show("Please enter a category name.", "Validation Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Create new category
                var category = new GameCategory
                {
                    Name = NameInput.Text.Trim(),
                    Icon = string.IsNullOrWhiteSpace(IconInput.Text) ? "📁" : IconInput.Text.Trim(),
                    Color = string.IsNullOrWhiteSpace(ColorInput.Text) ? "#8B5CF6" : ColorInput.Text.Trim()
                };

                _categoryService.AddCategory(category);
                CategoriesChanged = true;
                LoadCategories();
                ClearForm();

                ToastService.Instance.Success($"Category '{category.Name}' created");
            }
            else
            {
                // Switch to add mode
                _isAddMode = true;
                CategoryList.SelectedItem = null;
                ClearForm();
                AddButton.Content = "Add";
                NameInput.Focus();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCategory == null) return;

            // Validate
            if (string.IsNullOrWhiteSpace(NameInput.Text))
            {
                MessageBox.Show("Please enter a category name.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Update category
            _selectedCategory.Name = NameInput.Text.Trim();
            _selectedCategory.Icon = string.IsNullOrWhiteSpace(IconInput.Text) ? "📁" : IconInput.Text.Trim();
            _selectedCategory.Color = string.IsNullOrWhiteSpace(ColorInput.Text) ? "#8B5CF6" : ColorInput.Text.Trim();

            _categoryService.UpdateCategory(_selectedCategory);
            CategoriesChanged = true;
            LoadCategories();

            ToastService.Instance.Success($"Category '{_selectedCategory.Name}' updated");
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCategory == null) return;

            var result = MessageBox.Show(
                $"Are you sure you want to delete '{_selectedCategory.Name}'?\nThis will remove it from all games.",
                "Delete Category",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var name = _selectedCategory.Name;
                _categoryService.DeleteCategory(_selectedCategory.Id);
                CategoriesChanged = true;
                LoadCategories();
                ClearForm();

                ToastService.Instance.Info($"Category '{name}' deleted");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = CategoriesChanged;
            Close();
        }

        private void ClearForm()
        {
            _isAddMode = true;
            _selectedCategory = null;
            NameInput.Text = string.Empty;
            IconInput.Text = "📁";
            ColorInput.Text = "#8B5CF6";
            UpdateColorPreview();
            SaveButton.IsEnabled = false;
            DeleteButton.IsEnabled = false;
            AddButton.Content = "Add New";
        }

        private void ColorInput_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateColorPreview();
        }

        private void UpdateColorPreview()
        {
            try
            {
                var color = ColorInput.Text;
                if (!string.IsNullOrEmpty(color))
                {
                    ColorPreview.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
                }
            }
            catch
            {
                ColorPreview.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8B5CF6"));
            }
        }
    }
}
