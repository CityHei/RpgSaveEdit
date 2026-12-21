using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RpgMakerSaveEdit;

/// <summary>
/// One place for colour, type and control chrome.
/// The palette is sampled from the application icon: cream paper, mint ink,
/// warm black text. Chrome stays quiet, the data carries the colour.
/// </summary>
internal static class Theme
{
	// --- palette -----------------------------------------------------------
	public static readonly Color InkColor = Color.FromRgb(0x2B, 0x26, 0x22);
	public static readonly Color Ink2Color = Color.FromRgb(0x6B, 0x64, 0x5C);
	// 948C82 measured 3.04:1 on paper and 2.88:1 on the selected row: every 11px line using it
	// (ids, hints, group counts, placeholder) failed AA. 6F675D keeps the warm family at 5.1:1 / 4.8:1.
	public static readonly Color MutedColor = Color.FromRgb(0x6F, 0x67, 0x5D);
	public static readonly Color PaperColor = Color.FromRgb(0xF7, 0xF5, 0xF0);
	public static readonly Color SidebarColor = Color.FromRgb(0xF1, 0xEE, 0xE6);
	public static readonly Color SurfaceColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
	public static readonly Color LineColor = Color.FromRgb(0xE4, 0xDF, 0xD4);
	public static readonly Color LineSoftColor = Color.FromRgb(0xF0, 0xEC, 0xE3);
	public static readonly Color LineStrongColor = Color.FromRgb(0xD3, 0xCC, 0xBD);
	public static readonly Color AccentColor = Color.FromRgb(0x3F, 0x7A, 0x5E);
	public static readonly Color AccentHoverColor = Color.FromRgb(0x35, 0x6A, 0x51);
	public static readonly Color AccentSoftColor = Color.FromRgb(0xE9, 0xF1, 0xEC);
	public static readonly Color AccentLineColor = Color.FromRgb(0xB7, 0xD3, 0xC3);
	public static readonly Color CreamColor = Color.FromRgb(0xF6, 0xE9, 0xD3);
	public static readonly Color DangerColor = Color.FromRgb(0xA9, 0x51, 0x3A);
	public static readonly Color RowHoverColor = Color.FromRgb(0xF3, 0xF0, 0xE8);

	/// <summary>Selected row fill. AccentSoft (E9F1EC) was only a few luminance points away from both
	/// the hover tint and the paper, so after 全选 the whole grid looked like one smeared hover.</summary>
	public static readonly Color SelectionColor = Color.FromRgb(0xDC, 0xE9, 0xE1);

	public static readonly Brush Ink = Frozen(InkColor);
	public static readonly Brush Ink2 = Frozen(Ink2Color);
	public static readonly Brush Muted = Frozen(MutedColor);
	public static readonly Brush Paper = Frozen(PaperColor);
	public static readonly Brush Sidebar = Frozen(SidebarColor);
	public static readonly Brush Surface = Frozen(SurfaceColor);
	public static readonly Brush Line = Frozen(LineColor);
	public static readonly Brush LineStrong = Frozen(LineStrongColor);
	public static readonly Brush Accent = Frozen(AccentColor);
	public static readonly Brush AccentHover = Frozen(AccentHoverColor);
	public static readonly Brush AccentSoft = Frozen(AccentSoftColor);
	public static readonly Brush AccentLine = Frozen(AccentLineColor);
	public static readonly Brush Cream = Frozen(CreamColor);
	public static readonly Brush Danger = Frozen(DangerColor);
	public static readonly Brush RowHover = Frozen(RowHoverColor);
	public static readonly Brush Selection = Frozen(SelectionColor);
	public static readonly Brush White = Frozen(Colors.White);
	public static readonly Brush Transparent = Frozen(Colors.Transparent);

	// --- type --------------------------------------------------------------
	public const string UiFontName = "Segoe UI, Microsoft YaHei UI, Microsoft YaHei";
	public const string MonoFontName = "Consolas, Cascadia Mono, Courier New";

	public static readonly FontFamily UiFont = new FontFamily(UiFontName);
	public static readonly FontFamily MonoFont = new FontFamily(MonoFontName);

	public static readonly Typeface Regular = new Typeface(UiFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
	public static readonly Typeface Medium = new Typeface(UiFont, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
	public static readonly Typeface SemiBold = new Typeface(UiFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
	public static readonly Typeface Number = new Typeface(MonoFont, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

	// --- styles ------------------------------------------------------------
	private static Style _primaryButton;
	public static Style PrimaryButton
	{
		get
		{
			return _primaryButton ?? (_primaryButton = BuildButtonStyle("PrimaryButton", Accent, White, AccentHover, AccentLine, AccentSoft, Muted));
		}
	}
	private static Style _quietButton;
	public static Style QuietButton
	{
		get
		{
			return _quietButton ?? (_quietButton = BuildButtonStyle("QuietButton", Transparent, Ink2, RowHover, LineStrong, Transparent, Muted));
		}
	}
	private static Style _softButton;
	public static Style SoftButton
	{
		get
		{
			// Accent on AccentSoft measured 4.39:1 at 12.5px; AccentHover clears it at 5.5:1.
			return _softButton ?? (_softButton = BuildButtonStyle("SoftButton", AccentSoft, AccentHover, AccentLine, AccentLine, Transparent, Muted));
		}
	}
	private static Style _iconButton;
	public static Style IconButton
	{
		get
		{
			return _iconButton ?? (_iconButton = BuildIconButtonStyle());
		}
	}
	private static Style _listRow;
	public static Style ListRow
	{
		get
		{
			return _listRow ?? (_listRow = BuildListRowStyle());
		}
	}
	private static Style _field;
	public static Style Field
	{
		get
		{
			return _field ?? (_field = BuildTextFieldStyle());
		}
	}

	private static Style _scrollBars;
	public static Style ScrollBars
	{
		get
		{
			return _scrollBars ?? (_scrollBars = BuildScrollBarStyle());
		}
	}
	private static Style _check;
	public static Style Check
	{
		get
		{
			return _check ?? (_check = BuildCheckBoxStyle());
		}
	}

	private static Style _menuItemStyle;
	public static Style MenuItemStyle
	{
		get
		{
			return _menuItemStyle ?? (_menuItemStyle = BuildMenuItemStyle());
		}
	}

	private static Style _menuPopup;
	/// <summary>Popup chrome for a ContextMenu: no theme icon gutter, one rounded surface.</summary>
	public static Style MenuPopup
	{
		get
		{
			return _menuPopup ?? (_menuPopup = BuildMenuPopupStyle());
		}
	}

	private static Style _menuSeparator;
	public static Style MenuSeparator
	{
		get
		{
			return _menuSeparator ?? (_menuSeparator = BuildMenuSeparatorStyle());
		}
	}

	private static Dictionary<string, ControlTemplate> _templates;

	// --- small element helpers --------------------------------------------
	public static TextBlock Text(string text, double size, Brush color, FontWeight? weight = null, bool mono = false)
	{
		TextBlock block = new TextBlock
		{
			Text = text,
			FontSize = size,
			Foreground = color,
			FontFamily = mono ? MonoFont : UiFont,
			FontWeight = weight ?? FontWeights.Normal
		};
		TextOptions.SetTextFormattingMode(block, TextFormattingMode.Ideal);
		return block;
	}

	public static Border Hairline(double marginTop = 0.0, double marginBottom = 0.0)
	{
		return new Border
		{
			Height = 1.0,
			Background = Line,
			Margin = new Thickness(0.0, marginTop, 0.0, marginBottom)
		};
	}

	/// <summary>Hex literal for XAML markup. Alpha is kept: dropping it turned every
	/// translucent brush (Transparent among them) into opaque black.</summary>
	public static string Hex(Color color)
	{
		if (color.A == byte.MaxValue)
		{
			return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
		}
		return "#" + color.A.ToString("X2") + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
	}

	public static string Hex(Brush brush)
	{
		if (brush is SolidColorBrush solid)
		{
			return Hex(solid.Color);
		}
		// A gradient has no hex spelling; naming the keyword keeps the markup honest
		// instead of painting the slot black.
		return "Transparent";
	}

	private static SolidColorBrush Frozen(Color color)
	{
		SolidColorBrush brush = new SolidColorBrush(color);
		brush.Freeze();
		return brush;
	}

	private static ControlTemplate Template(string key, string xaml)
	{
		if (_templates == null)
		{
			_templates = new Dictionary<string, ControlTemplate>();
		}
		if (!_templates.TryGetValue(key, out ControlTemplate template))
		{
			template = (ControlTemplate)XamlReader.Parse(Ui.WithNamespaces(xaml));
			template.Seal();
			_templates[key] = template;
		}
		return template;
	}

	private static string Normalize(string xaml)
	{
		return "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
		       "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " + xaml.Trim();
	}

	private static Style BuildButtonStyle(string key, Brush background, Brush foreground, Brush hover, Brush border, Brush pressed, Brush disabledText)
	{
		ControlTemplate template = Template("Button." + key, $@"
<ControlTemplate TargetType='{{x:Type Button}}'>
  <Border x:Name='Bd' Background='{{TemplateBinding Background}}' BorderBrush='{{TemplateBinding BorderBrush}}'
          BorderThickness='{{TemplateBinding BorderThickness}}' CornerRadius='6' SnapsToDevicePixels='True'>
    <ContentPresenter x:Name='Cp' Margin='{{TemplateBinding Padding}}' HorizontalAlignment='{{TemplateBinding HorizontalContentAlignment}}' VerticalAlignment='{{TemplateBinding VerticalContentAlignment}}'
                      TextElement.FontFamily='{{TemplateBinding FontFamily}}' TextElement.FontSize='{{TemplateBinding FontSize}}'
                      TextElement.FontWeight='{{TemplateBinding FontWeight}}' TextElement.Foreground='{{TemplateBinding Foreground}}' />
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(hover)}' />
    </Trigger>
    <Trigger Property='IsPressed' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(pressed)}' />
    </Trigger>
    <Trigger Property='IsEnabled' Value='False'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(Color.FromRgb(0xEC, 0xE8, 0xDE))}' />
      <Setter TargetName='Bd' Property='BorderBrush' Value='{Hex(Color.FromRgb(0xE4, 0xDF, 0xD4))}' />
      <Setter TargetName='Cp' Property='TextElement.Foreground' Value='{Hex(Color.FromRgb(0xA8, 0xA1, 0x96))}' />
    </Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'>
      <Setter TargetName='Bd' Property='BorderBrush' Value='{Hex(AccentHoverColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");

		Style style = new Style(typeof(Button));
		style.Setters.Add(new Setter(Control.BackgroundProperty, background));
		style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
		style.Setters.Add(new Setter(Control.BorderBrushProperty, border));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1.0)));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 12.5));
		style.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Medium));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12.0, 6.0, 12.0, 7.0)));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
		style.Setters.Add(new Setter(Control.VerticalAlignmentProperty, VerticalAlignment.Center));
		style.Setters.Add(new Setter(Control.MinWidthProperty, 0.0));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 32.0));
		style.Setters.Add(new Setter(Control.TemplateProperty, template));
		style.Setters.Add(new Setter(Control.BackgroundProperty, background));
		style.Seal();
		return style;
	}

	private static Style BuildListRowStyle()
	{
		Style style = new Style(typeof(Button));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Transparent));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12.0, 0.0, 12.0, 0.0)));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("Button.Row", $@"
<ControlTemplate TargetType='{{x:Type Button}}'>
  <Border x:Name='Bd' Background='{{TemplateBinding Background}}' CornerRadius='6' SnapsToDevicePixels='True'>
    <ContentPresenter Margin='{{TemplateBinding Padding}}' HorizontalAlignment='{{TemplateBinding HorizontalContentAlignment}}'
                      VerticalAlignment='Center' TextElement.FontFamily='{{TemplateBinding FontFamily}}'
                      TextElement.FontSize='{{TemplateBinding FontSize}}' TextElement.Foreground='{{TemplateBinding Foreground}}' />
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(AccentSoftColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}
	private static Style BuildIconButtonStyle()
	{
		Style style = new Style(typeof(Button));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Transparent));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink2));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(Control.WidthProperty, 30.0));
		style.Setters.Add(new Setter(Control.HeightProperty, 30.0));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("Button.Icon", $@"
<ControlTemplate TargetType='{{x:Type Button}}'>
  <Border x:Name='Bd' Background='{{TemplateBinding Background}}' CornerRadius='6' SnapsToDevicePixels='True'>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(RowHoverColor)}' />
    </Trigger>
    <Trigger Property='IsPressed' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(LineColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private static Style BuildTextFieldStyle()
	{
		ControlTemplate template = Template("TextBox.Field", $@"
<ControlTemplate TargetType='{{x:Type TextBox}}'>
  <Border x:Name='Bd' Background='{{TemplateBinding Background}}' BorderBrush='{{TemplateBinding BorderBrush}}'
          BorderThickness='{{TemplateBinding BorderThickness}}' CornerRadius='6' SnapsToDevicePixels='True'>
    <!-- No Margin here: a TextBox already insets PART_ContentHost by its own Padding, so adding
         the padding again doubles it. That pushed the caret ~10px right of the placeholder (the
         caret looked like it sat between the first and second character of an empty box) and cut
         the bottom half off CJK glyphs, because 13px YaHei needs ~17.5px of line box and the
         doubled vertical padding left the viewport about 14px tall. -->
    <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='{{TemplateBinding VerticalContentAlignment}}' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden' Focusable='False' />
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Bd' Property='BorderBrush' Value='{Hex(LineStrongColor)}' />
    </Trigger>
    <Trigger Property='IsKeyboardFocusWithin' Value='True'>
      <Setter TargetName='Bd' Property='BorderBrush' Value='{Hex(AccentColor)}' />
      <Setter TargetName='Bd' Property='Background' Value='{Hex(SurfaceColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");

		Style style = new Style(typeof(TextBox));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Surface));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 32.0));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
		style.Setters.Add(new Setter(Control.BorderBrushProperty, Line));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1.0)));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(9.0, 4.0, 9.0, 4.0)));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
		style.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, Accent));
		// WPF paints the selection as an overlay on top of the glyphs, so a fully opaque brush hides the text.
		// Accent at 0.6 leaves the digits at 6.2:1 against the tinted block while the block itself stands out
		// from the white field (the old AccentSoft at 0.4 resolved to ~#FAFCFB, i.e. invisible).
		style.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, Accent));
		style.Setters.Add(new Setter(TextBoxBase.SelectionOpacityProperty, 0.6));
		style.Setters.Add(new Setter(Control.TemplateProperty, template));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Seal();
		return style;
	}

	private static Style BuildScrollBarStyle()
	{
		string thumb = $@"
    <Thumb>
      <Thumb.Template>
        <ControlTemplate TargetType='{{x:Type Thumb}}'>
          <Border x:Name='Tb' Background='{Hex(Color.FromRgb(0xC9, 0xC2, 0xB4))}' CornerRadius='4'
                  Margin='2,0' />
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Tb' Property='Background' Value='{Hex(Color.FromRgb(0xAF, 0xA7, 0x98))}' />
            </Trigger>
            <Trigger Property='IsDragging' Value='True'>
              <Setter TargetName='Tb' Property='Background' Value='{Hex(Color.FromRgb(0x99, 0x91, 0x82))}' />
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Thumb.Template>
    </Thumb>";

		string xamlVertical = $@"
<ControlTemplate TargetType='{{x:Type ScrollBar}}'>
  <Grid Background='Transparent' Width='10'>
    <Track x:Name='PART_Track' IsDirectionReversed='True' Focusable='False'>
      <Track.DecreaseRepeatButton>
        <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False' />
      </Track.DecreaseRepeatButton>
      <Track.Thumb>{thumb}</Track.Thumb>
      <Track.IncreaseRepeatButton>
        <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False' />
      </Track.IncreaseRepeatButton>
    </Track>
  </Grid>
</ControlTemplate>";

		string xamlHorizontal = $@"
<ControlTemplate TargetType='{{x:Type ScrollBar}}'>
  <Grid Background='Transparent' Height='10'>
    <Track x:Name='PART_Track' Focusable='False'>
      <Track.DecreaseRepeatButton>
        <RepeatButton Command='ScrollBar.PageLeftCommand' Opacity='0' Focusable='False' />
      </Track.DecreaseRepeatButton>
      <Track.Thumb>{thumb}</Track.Thumb>
      <Track.IncreaseRepeatButton>
        <RepeatButton Command='ScrollBar.PageRightCommand' Opacity='0' Focusable='False' />
      </Track.IncreaseRepeatButton>
    </Track>
  </Grid>
</ControlTemplate>";

		Style style = new Style(typeof(ScrollBar));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Transparent));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("ScrollBar.Vertical", xamlVertical)));
		Trigger horizontalTrigger = new Trigger
		{
			Property = ScrollBar.OrientationProperty,
			Value = Orientation.Horizontal
		};
		horizontalTrigger.Setters.Add(new Setter(Control.TemplateProperty, Template("ScrollBar.Horizontal", xamlHorizontal)));
		style.Triggers.Add(horizontalTrigger);
		style.Seal();
		return style;
	}

	private static Style BuildCheckBoxStyle()
	{
		Style style = new Style(typeof(CheckBox));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
		style.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("CheckBox.Box", $@"
<ControlTemplate TargetType='{{x:Type CheckBox}}'>
  <StackPanel Orientation='Horizontal' Background='Transparent'>
    <Border x:Name='Box' Width='17' Height='17' CornerRadius='4' Background='{Hex(SurfaceColor)}'
            BorderBrush='{Hex(LineStrongColor)}' BorderThickness='1' VerticalAlignment='Center'>
      <Path x:Name='Tick' Data='M 3,8.5 L 6.8,12 L 13.5,4.5' Stroke='{Hex(SurfaceColor)}' StrokeThickness='1.8'
            StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed' />
    </Border>
    <ContentPresenter Margin='10,0,0,0' VerticalAlignment='Center' />
  </StackPanel>
  <ControlTemplate.Triggers>
    <Trigger Property='IsChecked' Value='True'>
      <Setter TargetName='Box' Property='Background' Value='{Hex(AccentColor)}' />
      <Setter TargetName='Box' Property='BorderBrush' Value='{Hex(AccentColor)}' />
      <Setter TargetName='Tick' Property='Visibility' Value='Visible' />
    </Trigger>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='Box' Property='BorderBrush' Value='{Hex(AccentColor)}' />
    </Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'>
      <Setter TargetName='Box' Property='BorderBrush' Value='{Hex(AccentHoverColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private static Style BuildMenuItemStyle()
	{
		Style style = new Style(typeof(MenuItem));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(13.0, 7.0, 13.0, 8.0)));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 180.0));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("MenuItem.Row", $@"
<ControlTemplate TargetType='{{x:Type MenuItem}}'>
  <Border x:Name='Bd' Background='Transparent' CornerRadius='5' Padding='{{TemplateBinding Padding}}' SnapsToDevicePixels='True'>
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='*' />
        <ColumnDefinition Width='Auto' />
      </Grid.ColumnDefinitions>
      <ContentPresenter ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center' />
      <TextBlock x:Name='Gesture' Grid.Column='1' Margin='26,0,0,0' VerticalAlignment='Center' FontSize='11.5'
                 FontFamily='{MonoFontName}' Foreground='{Hex(MutedColor)}' Text='{{TemplateBinding InputGestureText}}' />
    </Grid>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsHighlighted' Value='True'>
      <Setter TargetName='Bd' Property='Background' Value='{Hex(AccentSoftColor)}' />
      <Setter TargetName='Gesture' Property='Foreground' Value='{Hex(Ink2Color)}' />
    </Trigger>
    <Trigger Property='IsEnabled' Value='False'>
      <Setter Property='Foreground' Value='{Hex(MutedColor)}' />
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	/// <summary>
	/// The stock ContextMenu template reserves a ~28px icon gutter on the left and paints it
	/// with a system grey. Our items have no icons, so that gutter just pushed the text off the
	/// surface and stopped the hover highlight short of the left edge: own the template instead.
	/// </summary>
	private static Style BuildMenuPopupStyle()
	{
		Style style = new Style(typeof(ContextMenu));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Surface));
		style.Setters.Add(new Setter(Control.BorderBrushProperty, LineStrong));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1.0)));
		style.Setters.Add(new Setter(Control.FontFamilyProperty, UiFont));
		style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 196.0));
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("ContextMenu.Popup", @"
<ControlTemplate TargetType='{x:Type ContextMenu}'>
  <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
          BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7' Padding='4,5,4,5'
          SnapsToDevicePixels='True'>
    <ScrollViewer Focusable='False' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Auto'>
      <ItemsPresenter SnapsToDevicePixels='True' />
    </ScrollViewer>
  </Border>
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	private static Style BuildMenuSeparatorStyle()
	{
		Style style = new Style(typeof(Separator));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Line));
		style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(10.0, 4.0, 10.0, 4.0)));
		// The stock template draws its own system-grey rule and ignores Background.
		style.Setters.Add(new Setter(Control.TemplateProperty, Template("Separator.Menu", @"
<ControlTemplate TargetType='{x:Type Separator}'>
  <Border Background='{TemplateBinding Background}' Height='1' SnapsToDevicePixels='True' />
</ControlTemplate>")));
		style.Seal();
		return style;
	}

	/// <summary>Style for a scroll bar anywhere in the window (implicit).</summary>
	public static void Install(Window window)
	{
		window.Resources[typeof(ScrollBar)] = ScrollBars;
		window.Resources[typeof(TextBox)] = Field;
		window.Resources[typeof(CheckBox)] = Check;
	}
}









