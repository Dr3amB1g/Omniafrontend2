using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OMNIA.Models;

namespace OMNIA.Controls
{
    /// <summary>
    /// Slide-out cart panel showing items, totals, and checkout
    /// </summary>
    public partial class CartSidePanel : UserControl
    {
        public CartSidePanel()
        {
            InitializeComponent();
        }

        #region Dependency Properties

        public static readonly DependencyProperty IsOpenProperty =
            DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(CartSidePanel),
                new PropertyMetadata(false));

        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        public static readonly DependencyProperty CartItemsProperty =
            DependencyProperty.Register(nameof(CartItems), typeof(ObservableCollection<CartItem>), typeof(CartSidePanel),
                new PropertyMetadata(null, OnCartItemsChanged));

        public ObservableCollection<CartItem> CartItems
        {
            get => (ObservableCollection<CartItem>)GetValue(CartItemsProperty);
            set => SetValue(CartItemsProperty, value);
        }

        private static void OnCartItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CartSidePanel panel)
            {
                panel.UpdateItemCount();
            }
        }

        public static readonly DependencyProperty ItemCountProperty =
            DependencyProperty.Register(nameof(ItemCount), typeof(int), typeof(CartSidePanel),
                new PropertyMetadata(0, OnItemCountChanged));

        public int ItemCount
        {
            get => (int)GetValue(ItemCountProperty);
            set => SetValue(ItemCountProperty, value);
        }

        private static void OnItemCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CartSidePanel panel)
            {
                panel.HasItems = (int)e.NewValue > 0;
                panel.IsCartEmpty = (int)e.NewValue == 0;
            }
        }

        public static readonly DependencyProperty HasItemsProperty =
            DependencyProperty.Register(nameof(HasItems), typeof(bool), typeof(CartSidePanel),
                new PropertyMetadata(false));

        public bool HasItems
        {
            get => (bool)GetValue(HasItemsProperty);
            private set => SetValue(HasItemsProperty, value);
        }

        public static readonly DependencyProperty IsCartEmptyProperty =
            DependencyProperty.Register(nameof(IsCartEmpty), typeof(bool), typeof(CartSidePanel),
                new PropertyMetadata(true));

        public bool IsCartEmpty
        {
            get => (bool)GetValue(IsCartEmptyProperty);
            private set => SetValue(IsCartEmptyProperty, value);
        }

        #endregion

        #region Price Properties

        public static readonly DependencyProperty SubtotalProperty =
            DependencyProperty.Register(nameof(Subtotal), typeof(string), typeof(CartSidePanel),
                new PropertyMetadata("$0.00"));

        public string Subtotal
        {
            get => (string)GetValue(SubtotalProperty);
            set => SetValue(SubtotalProperty, value);
        }

        public static readonly DependencyProperty SavingsProperty =
            DependencyProperty.Register(nameof(Savings), typeof(string), typeof(CartSidePanel),
                new PropertyMetadata("-$0.00"));

        public string Savings
        {
            get => (string)GetValue(SavingsProperty);
            set => SetValue(SavingsProperty, value);
        }

        public static readonly DependencyProperty HasSavingsProperty =
            DependencyProperty.Register(nameof(HasSavings), typeof(bool), typeof(CartSidePanel),
                new PropertyMetadata(false));

        public bool HasSavings
        {
            get => (bool)GetValue(HasSavingsProperty);
            set => SetValue(HasSavingsProperty, value);
        }

        public static readonly DependencyProperty TotalProperty =
            DependencyProperty.Register(nameof(Total), typeof(string), typeof(CartSidePanel),
                new PropertyMetadata("$0.00"));

        public string Total
        {
            get => (string)GetValue(TotalProperty);
            set => SetValue(TotalProperty, value);
        }

        #endregion

        #region Commands

        public static readonly DependencyProperty CloseCommandProperty =
            DependencyProperty.Register(nameof(CloseCommand), typeof(ICommand), typeof(CartSidePanel));

        public ICommand CloseCommand
        {
            get => (ICommand)GetValue(CloseCommandProperty);
            set => SetValue(CloseCommandProperty, value);
        }

        public static readonly DependencyProperty RemoveFromCartCommandProperty =
            DependencyProperty.Register(nameof(RemoveFromCartCommand), typeof(ICommand), typeof(CartSidePanel));

        public ICommand RemoveFromCartCommand
        {
            get => (ICommand)GetValue(RemoveFromCartCommandProperty);
            set => SetValue(RemoveFromCartCommandProperty, value);
        }

        public static readonly DependencyProperty CheckoutCommandProperty =
            DependencyProperty.Register(nameof(CheckoutCommand), typeof(ICommand), typeof(CartSidePanel));

        public ICommand CheckoutCommand
        {
            get => (ICommand)GetValue(CheckoutCommandProperty);
            set => SetValue(CheckoutCommandProperty, value);
        }

        public static readonly DependencyProperty ClearCartCommandProperty =
            DependencyProperty.Register(nameof(ClearCartCommand), typeof(ICommand), typeof(CartSidePanel));

        public ICommand ClearCartCommand
        {
            get => (ICommand)GetValue(ClearCartCommandProperty);
            set => SetValue(ClearCartCommandProperty, value);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Update totals from CartSummary
        /// </summary>
        public void UpdateSummary(CartSummary summary)
        {
            if (summary == null) return;

            Subtotal = summary.SubtotalDisplay;
            Total = summary.TotalDisplay;
            HasSavings = summary.HasSavings;
            if (summary.HasSavings)
            {
                Savings = $"-{summary.SavingsDisplay}";
            }
        }

        /// <summary>
        /// Open the cart panel
        /// </summary>
        public void Open()
        {
            IsOpen = true;
        }

        /// <summary>
        /// Close the cart panel
        /// </summary>
        public void Close()
        {
            IsOpen = false;
        }

        /// <summary>
        /// Toggle the cart panel
        /// </summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
        }

        #endregion

        #region Private Methods

        private void UpdateItemCount()
        {
            ItemCount = CartItems?.Count ?? 0;
        }

        #endregion
    }
}
