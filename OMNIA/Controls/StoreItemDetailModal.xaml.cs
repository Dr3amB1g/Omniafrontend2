using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OMNIA.Models;

namespace OMNIA.Controls
{
    /// <summary>
    /// Modal for displaying detailed store item information with previews
    /// </summary>
    public partial class StoreItemDetailModal : UserControl
    {
        public StoreItemDetailModal()
        {
            InitializeComponent();
        }

        #region Core Properties

        public static readonly DependencyProperty IsOpenProperty =
            DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        public static readonly DependencyProperty ItemNameProperty =
            DependencyProperty.Register(nameof(ItemName), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Item Name"));

        public string ItemName
        {
            get => (string)GetValue(ItemNameProperty);
            set => SetValue(ItemNameProperty, value);
        }

        public static readonly DependencyProperty ItemDescriptionProperty =
            DependencyProperty.Register(nameof(ItemDescription), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Item description goes here."));

        public string ItemDescription
        {
            get => (string)GetValue(ItemDescriptionProperty);
            set => SetValue(ItemDescriptionProperty, value);
        }

        public static readonly DependencyProperty ItemCategoryProperty =
            DependencyProperty.Register(nameof(ItemCategory), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Theme"));

        public string ItemCategory
        {
            get => (string)GetValue(ItemCategoryProperty);
            set => SetValue(ItemCategoryProperty, value);
        }

        public static readonly DependencyProperty PriceDisplayProperty =
            DependencyProperty.Register(nameof(PriceDisplay), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Free"));

        public string PriceDisplay
        {
            get => (string)GetValue(PriceDisplayProperty);
            set => SetValue(PriceDisplayProperty, value);
        }

        #endregion

        #region Item Type Flags

        public static readonly DependencyProperty IsThemeItemProperty =
            DependencyProperty.Register(nameof(IsThemeItem), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool IsThemeItem
        {
            get => (bool)GetValue(IsThemeItemProperty);
            set => SetValue(IsThemeItemProperty, value);
        }

        public static readonly DependencyProperty IsWidgetItemProperty =
            DependencyProperty.Register(nameof(IsWidgetItem), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool IsWidgetItem
        {
            get => (bool)GetValue(IsWidgetItemProperty);
            set => SetValue(IsWidgetItemProperty, value);
        }

        public static readonly DependencyProperty IsFrameItemProperty =
            DependencyProperty.Register(nameof(IsFrameItem), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool IsFrameItem
        {
            get => (bool)GetValue(IsFrameItemProperty);
            set => SetValue(IsFrameItemProperty, value);
        }

        #endregion

        #region Theme Properties

        public static readonly DependencyProperty SelectedThemeProperty =
            DependencyProperty.Register(nameof(SelectedTheme), typeof(Theme), typeof(StoreItemDetailModal),
                new PropertyMetadata(null, OnSelectedThemeChanged));

        public Theme SelectedTheme
        {
            get => (Theme)GetValue(SelectedThemeProperty);
            set => SetValue(SelectedThemeProperty, value);
        }

        private static void OnSelectedThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is StoreItemDetailModal modal && e.NewValue is Theme theme)
            {
                modal.UpdateThemeBrushes(theme.ThemeData);
            }
        }

        public Brush ThemePrimaryBrush
        {
            get => (Brush)GetValue(ThemePrimaryBrushProperty);
            set => SetValue(ThemePrimaryBrushProperty, value);
        }
        public static readonly DependencyProperty ThemePrimaryBrushProperty =
            DependencyProperty.Register(nameof(ThemePrimaryBrush), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x35))));

        public Brush ThemeAccentBrush
        {
            get => (Brush)GetValue(ThemeAccentBrushProperty);
            set => SetValue(ThemeAccentBrushProperty, value);
        }
        public static readonly DependencyProperty ThemeAccentBrushProperty =
            DependencyProperty.Register(nameof(ThemeAccentBrush), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6))));

        public Brush ThemeSecondaryBrush
        {
            get => (Brush)GetValue(ThemeSecondaryBrushProperty);
            set => SetValue(ThemeSecondaryBrushProperty, value);
        }
        public static readonly DependencyProperty ThemeSecondaryBrushProperty =
            DependencyProperty.Register(nameof(ThemeSecondaryBrush), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x2E))));

        public Brush ThemeTertiaryBrush
        {
            get => (Brush)GetValue(ThemeTertiaryBrushProperty);
            set => SetValue(ThemeTertiaryBrushProperty, value);
        }
        public static readonly DependencyProperty ThemeTertiaryBrushProperty =
            DependencyProperty.Register(nameof(ThemeTertiaryBrush), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x2D, 0x2D, 0x3D))));

        private void UpdateThemeBrushes(ThemeColors? colors)
        {
            if (colors == null) return;
            ThemePrimaryBrush = ParseBrush(colors.Primary, "#FF6B35");
            ThemeAccentBrush = ParseBrush(colors.Accent, "#8B5CF6");
            ThemeSecondaryBrush = ParseBrush(colors.Secondary, "#1E1E2E");
            ThemeTertiaryBrush = ParseBrush(colors.Tertiary, "#2D2D3D");
        }

        #endregion

        #region Widget Properties

        public static readonly DependencyProperty WidgetIconProperty =
            DependencyProperty.Register(nameof(WidgetIcon), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("📦"));

        public string WidgetIcon
        {
            get => (string)GetValue(WidgetIconProperty);
            set => SetValue(WidgetIconProperty, value);
        }

        public static readonly DependencyProperty WidgetSizeDisplayProperty =
            DependencyProperty.Register(nameof(WidgetSizeDisplay), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("2x2"));

        public string WidgetSizeDisplay
        {
            get => (string)GetValue(WidgetSizeDisplayProperty);
            set => SetValue(WidgetSizeDisplayProperty, value);
        }

        #endregion

        #region Frame Properties

        public static readonly DependencyProperty FrameRarityProperty =
            DependencyProperty.Register(nameof(FrameRarity), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Common"));

        public string FrameRarity
        {
            get => (string)GetValue(FrameRarityProperty);
            set => SetValue(FrameRarityProperty, value);
        }

        public static readonly DependencyProperty FrameRarityBrushProperty =
            DependencyProperty.Register(nameof(FrameRarityBrush), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E))));

        public Brush FrameRarityBrush
        {
            get => (Brush)GetValue(FrameRarityBrushProperty);
            set => SetValue(FrameRarityBrushProperty, value);
        }

        #endregion

        #region Badge Properties

        public static readonly DependencyProperty HasBadgeProperty =
            DependencyProperty.Register(nameof(HasBadge), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool HasBadge
        {
            get => (bool)GetValue(HasBadgeProperty);
            set => SetValue(HasBadgeProperty, value);
        }

        public static readonly DependencyProperty BadgeTextProperty =
            DependencyProperty.Register(nameof(BadgeText), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata(""));

        public string BadgeText
        {
            get => (string)GetValue(BadgeTextProperty);
            set => SetValue(BadgeTextProperty, value);
        }

        public static readonly DependencyProperty BadgeBackgroundProperty =
            DependencyProperty.Register(nameof(BadgeBackground), typeof(Brush), typeof(StoreItemDetailModal),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6))));

        public Brush BadgeBackground
        {
            get => (Brush)GetValue(BadgeBackgroundProperty);
            set => SetValue(BadgeBackgroundProperty, value);
        }

        #endregion

        #region Sale Properties

        public static readonly DependencyProperty IsOnSaleProperty =
            DependencyProperty.Register(nameof(IsOnSale), typeof(bool), typeof(StoreItemDetailModal),
                new PropertyMetadata(false));

        public bool IsOnSale
        {
            get => (bool)GetValue(IsOnSaleProperty);
            set => SetValue(IsOnSaleProperty, value);
        }

        public static readonly DependencyProperty SaleTextProperty =
            DependencyProperty.Register(nameof(SaleText), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("-20%"));

        public string SaleText
        {
            get => (string)GetValue(SaleTextProperty);
            set => SetValue(SaleTextProperty, value);
        }

        public static readonly DependencyProperty OriginalPriceProperty =
            DependencyProperty.Register(nameof(OriginalPrice), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata(""));

        public string OriginalPrice
        {
            get => (string)GetValue(OriginalPriceProperty);
            set => SetValue(OriginalPriceProperty, value);
        }

        #endregion

        #region Action Properties

        public static readonly DependencyProperty PrimaryActionTextProperty =
            DependencyProperty.Register(nameof(PrimaryActionText), typeof(string), typeof(StoreItemDetailModal),
                new PropertyMetadata("Add to Cart"));

        public string PrimaryActionText
        {
            get => (string)GetValue(PrimaryActionTextProperty);
            set => SetValue(PrimaryActionTextProperty, value);
        }

        public static readonly DependencyProperty CloseCommandProperty =
            DependencyProperty.Register(nameof(CloseCommand), typeof(ICommand), typeof(StoreItemDetailModal));

        public ICommand CloseCommand
        {
            get => (ICommand)GetValue(CloseCommandProperty);
            set => SetValue(CloseCommandProperty, value);
        }

        public static readonly DependencyProperty PrimaryActionCommandProperty =
            DependencyProperty.Register(nameof(PrimaryActionCommand), typeof(ICommand), typeof(StoreItemDetailModal));

        public ICommand PrimaryActionCommand
        {
            get => (ICommand)GetValue(PrimaryActionCommandProperty);
            set => SetValue(PrimaryActionCommandProperty, value);
        }

        public static readonly DependencyProperty ToggleWishlistCommandProperty =
            DependencyProperty.Register(nameof(ToggleWishlistCommand), typeof(ICommand), typeof(StoreItemDetailModal));

        public ICommand ToggleWishlistCommand
        {
            get => (ICommand)GetValue(ToggleWishlistCommandProperty);
            set => SetValue(ToggleWishlistCommandProperty, value);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Configure modal for a Theme item
        /// </summary>
        public void ShowTheme(Theme theme)
        {
            IsThemeItem = true;
            IsWidgetItem = false;
            IsFrameItem = false;

            SelectedTheme = theme;
            ItemName = theme.Name;
            ItemDescription = theme.Description ?? "A beautiful theme to personalize your OMNIA experience.";
            ItemCategory = "Theme";
            PriceDisplay = theme.PriceDisplay;

            SetBadge(theme.AccessBadge, theme.AccessBadgeColor);
            SetActionButton(theme);

            IsOpen = true;
        }

        /// <summary>
        /// Configure modal for a Widget item
        /// </summary>
        public void ShowWidget(DashboardWidget widget)
        {
            IsThemeItem = false;
            IsWidgetItem = true;
            IsFrameItem = false;

            ItemName = widget.Name;
            ItemDescription = widget.Description ?? "Add this widget to your dashboard for enhanced functionality.";
            ItemCategory = widget.WidgetTypeDisplayName;
            PriceDisplay = widget.PriceDisplay;
            WidgetIcon = widget.WidgetTypeIcon;
            WidgetSizeDisplay = widget.SizeDisplay;

            SetBadge(widget.AccessBadge, widget.ActionButtonColor);
            SetActionButton(widget);

            IsOpen = true;
        }

        /// <summary>
        /// Configure modal for a Frame item
        /// </summary>
        public void ShowFrame(ProfileFrame frame)
        {
            IsThemeItem = false;
            IsWidgetItem = false;
            IsFrameItem = true;

            ItemName = frame.Name;
            ItemDescription = frame.Description ?? "A decorative frame for your profile picture.";
            ItemCategory = "Profile Frame";
            PriceDisplay = frame.PriceDisplay;
            FrameRarity = frame.RarityDisplayName;
            FrameRarityBrush = ParseBrush(frame.RarityColor, "#9E9E9E");

            SetBadge(frame.AccessBadge, frame.RarityColor);
            SetActionButton(frame);

            IsOpen = true;
        }

        /// <summary>
        /// Close the modal
        /// </summary>
        public void Close()
        {
            IsOpen = false;
        }

        #endregion

        #region Private Helpers

        private void SetBadge(string? badgeText, string? color)
        {
            HasBadge = !string.IsNullOrEmpty(badgeText);
            BadgeText = badgeText ?? "";
            BadgeBackground = ParseBrush(color, "#8B5CF6");
        }

        private void SetActionButton(Theme theme)
        {
            if (theme.IsActiveTheme)
            {
                PrimaryActionText = "Applied";
            }
            else if (theme.IsOwned || theme.CanAccess)
            {
                PrimaryActionText = "Apply Theme";
            }
            else if (theme.PriceCents > 0)
            {
                PrimaryActionText = "Add to Cart";
            }
            else
            {
                PrimaryActionText = "Get Free";
            }
        }

        private void SetActionButton(DashboardWidget widget)
        {
            if (widget.IsOwned)
            {
                PrimaryActionText = "Add to Dashboard";
            }
            else if (widget.CanAccess)
            {
                PrimaryActionText = "Add to Dashboard";
            }
            else if (widget.PriceCents > 0)
            {
                PrimaryActionText = "Add to Cart";
            }
            else
            {
                PrimaryActionText = "Get Free";
            }
        }

        private void SetActionButton(ProfileFrame frame)
        {
            if (frame.IsActive)
            {
                PrimaryActionText = "Equipped";
            }
            else if (frame.IsOwned || frame.CanAccess)
            {
                PrimaryActionText = "Equip Frame";
            }
            else if (frame.PriceCents > 0)
            {
                PrimaryActionText = "Add to Cart";
            }
            else
            {
                PrimaryActionText = "Get Free";
            }
        }

        private static SolidColorBrush ParseBrush(string? hex, string fallback)
        {
            try
            {
                var colorStr = string.IsNullOrEmpty(hex) ? fallback : hex;
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorStr));
            }
            catch
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallback));
            }
        }

        #endregion
    }
}
