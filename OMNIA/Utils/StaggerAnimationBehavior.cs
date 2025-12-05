using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OMNIA.Utils
{
    /// <summary>
    /// Attached behavior for staggered entrance animations on ItemsControl children.
    /// Usage: utils:StaggerAnimationBehavior.IsEnabled="True" utils:StaggerAnimationBehavior.DelayMs="50"
    /// </summary>
    public static class StaggerAnimationBehavior
    {
        #region IsEnabled Attached Property

        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(StaggerAnimationBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(DependencyObject obj) =>
            (bool)obj.GetValue(IsEnabledProperty);

        public static void SetIsEnabled(DependencyObject obj, bool value) =>
            obj.SetValue(IsEnabledProperty, value);

        #endregion

        #region DelayMs Attached Property

        public static readonly DependencyProperty DelayMsProperty =
            DependencyProperty.RegisterAttached(
                "DelayMs",
                typeof(int),
                typeof(StaggerAnimationBehavior),
                new PropertyMetadata(50));

        public static int GetDelayMs(DependencyObject obj) =>
            (int)obj.GetValue(DelayMsProperty);

        public static void SetDelayMs(DependencyObject obj, int value) =>
            obj.SetValue(DelayMsProperty, value);

        #endregion

        #region AnimationType Attached Property

        public static readonly DependencyProperty AnimationTypeProperty =
            DependencyProperty.RegisterAttached(
                "AnimationType",
                typeof(StaggerAnimationType),
                typeof(StaggerAnimationBehavior),
                new PropertyMetadata(StaggerAnimationType.FadeUp));

        public static StaggerAnimationType GetAnimationType(DependencyObject obj) =>
            (StaggerAnimationType)obj.GetValue(AnimationTypeProperty);

        public static void SetAnimationType(DependencyObject obj, StaggerAnimationType value) =>
            obj.SetValue(AnimationTypeProperty, value);

        #endregion

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ItemsControl itemsControl && (bool)e.NewValue)
            {
                itemsControl.Loaded += OnItemsControlLoaded;

                // Trigger animation when visibility changes (for cached views)
                itemsControl.IsVisibleChanged += (s, args) =>
                {
                    if ((bool)args.NewValue && itemsControl.Items.Count > 0)
                    {
                        itemsControl.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                        {
                            AnimateItems(itemsControl);
                        }));
                    }
                };

                // Also handle when items change
                itemsControl.ItemContainerGenerator.StatusChanged += (s, args) =>
                {
                    if (itemsControl.ItemContainerGenerator.Status == System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated)
                    {
                        // Delay slightly to ensure containers are ready
                        itemsControl.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                        {
                            AnimateItems(itemsControl);
                        }));
                    }
                };
            }
        }

        private static void OnItemsControlLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is ItemsControl itemsControl)
            {
                AnimateItems(itemsControl);
            }
        }

        private static void AnimateItems(ItemsControl itemsControl)
        {
            int delayMs = GetDelayMs(itemsControl);
            var animationType = GetAnimationType(itemsControl);

            for (int i = 0; i < itemsControl.Items.Count; i++)
            {
                var container = itemsControl.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
                if (container != null)
                {
                    AnimateElement(container, i * delayMs, animationType);
                }
            }
        }

        private static void AnimateElement(FrameworkElement element, int delayMs, StaggerAnimationType animationType)
        {
            // Set initial state
            element.Opacity = 0;

            // Ensure transform exists
            if (element.RenderTransform == null || element.RenderTransform == Transform.Identity)
            {
                element.RenderTransform = new TranslateTransform(0, 0);
                element.RenderTransformOrigin = new Point(0.5, 0.5);
            }

            var translateTransform = element.RenderTransform as TranslateTransform;
            if (translateTransform == null)
            {
                // If it's a different transform type, wrap it
                var transformGroup = new TransformGroup();
                transformGroup.Children.Add(new TranslateTransform(0, 0));
                if (element.RenderTransform != Transform.Identity)
                {
                    transformGroup.Children.Add(element.RenderTransform);
                }
                element.RenderTransform = transformGroup;
                translateTransform = transformGroup.Children[0] as TranslateTransform;
            }

            // Set initial position based on animation type
            switch (animationType)
            {
                case StaggerAnimationType.FadeUp:
                    translateTransform!.Y = 20;
                    break;
                case StaggerAnimationType.FadeDown:
                    translateTransform!.Y = -20;
                    break;
                case StaggerAnimationType.FadeLeft:
                    translateTransform!.X = 30;
                    break;
                case StaggerAnimationType.FadeRight:
                    translateTransform!.X = -30;
                    break;
                case StaggerAnimationType.Scale:
                    element.RenderTransform = new ScaleTransform(0.8, 0.8);
                    element.RenderTransformOrigin = new Point(0.5, 0.5);
                    break;
            }

            // Create storyboard with delay
            var storyboard = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(delayMs) };

            // Fade in
            var fadeAnimation = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(fadeAnimation, element);
            Storyboard.SetTargetProperty(fadeAnimation, new PropertyPath("Opacity"));
            storyboard.Children.Add(fadeAnimation);

            // Transform animation based on type
            DoubleAnimation transformAnimation;
            switch (animationType)
            {
                case StaggerAnimationType.FadeUp:
                case StaggerAnimationType.FadeDown:
                    transformAnimation = new DoubleAnimation
                    {
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(350),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Storyboard.SetTarget(transformAnimation, element);
                    Storyboard.SetTargetProperty(transformAnimation, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
                    storyboard.Children.Add(transformAnimation);
                    break;

                case StaggerAnimationType.FadeLeft:
                case StaggerAnimationType.FadeRight:
                    transformAnimation = new DoubleAnimation
                    {
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(350),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Storyboard.SetTarget(transformAnimation, element);
                    Storyboard.SetTargetProperty(transformAnimation, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));
                    storyboard.Children.Add(transformAnimation);
                    break;

                case StaggerAnimationType.Scale:
                    var scaleXAnimation = new DoubleAnimation
                    {
                        To = 1,
                        Duration = TimeSpan.FromMilliseconds(350),
                        EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }
                    };
                    Storyboard.SetTarget(scaleXAnimation, element);
                    Storyboard.SetTargetProperty(scaleXAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
                    storyboard.Children.Add(scaleXAnimation);

                    var scaleYAnimation = new DoubleAnimation
                    {
                        To = 1,
                        Duration = TimeSpan.FromMilliseconds(350),
                        EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }
                    };
                    Storyboard.SetTarget(scaleYAnimation, element);
                    Storyboard.SetTargetProperty(scaleYAnimation, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
                    storyboard.Children.Add(scaleYAnimation);
                    break;
            }

            storyboard.Begin();
        }
    }

    public enum StaggerAnimationType
    {
        FadeUp,
        FadeDown,
        FadeLeft,
        FadeRight,
        Scale
    }
}
