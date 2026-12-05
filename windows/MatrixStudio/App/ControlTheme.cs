using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using MatrixStudio.Core;
namespace MatrixStudio;
static class ControlTheme
{
    public static SolidColorBrush Brush(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    public static Brush Contrast(Rgb c)=>c.R*.299+c.G*.587+c.B*.114>155?Brushes.Black:Brushes.White;
    public static void Apply(Window window)
    {
        window.Background=Brush("#111C29");window.Foreground=Brush("#EDF4FB");window.FontFamily=new FontFamily("Segoe UI");window.FontSize=13;
        var dictionary=(ResourceDictionary)XamlReader.Parse("""
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style TargetType="TextBlock"><Setter Property="Foreground" Value="#EDF4FB"/></Style>
  <Style TargetType="TextBox">
    <Setter Property="Background" Value="#112031"/><Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="BorderBrush" Value="#52708A"/>
    <Setter Property="CaretBrush" Value="White"/><Setter Property="Padding" Value="8,5"/><Setter Property="MinHeight" Value="34"/>
    <Setter Property="VerticalContentAlignment" Value="Center"/><Setter Property="HorizontalContentAlignment" Value="Center"/>
  </Style>
  <Style TargetType="Button">
    <Setter Property="Background" Value="#30475E"/><Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="BorderBrush" Value="#52708A"/>
    <Setter Property="Padding" Value="8,5"/><Setter Property="MinHeight" Value="34"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
      <Border x:Name="chrome" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="5" Padding="{TemplateBinding Padding}">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="chrome" Property="BorderBrush" Value="#94C9F0"/></Trigger>
        <Trigger Property="IsPressed" Value="True"><Setter TargetName="chrome" Property="Opacity" Value=".75"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter TargetName="chrome" Property="Opacity" Value=".45"/></Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="chrome" Property="BorderBrush" Value="#FFFFFF"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="ComboBoxItem">
    <Setter Property="Background" Value="#112031"/><Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="Padding" Value="8,5"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBoxItem">
      <Border x:Name="item" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}"><ContentPresenter/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="item" Property="Background" Value="#345571"/></Trigger>
        <Trigger Property="IsSelected" Value="True"><Setter TargetName="item" Property="Background" Value="#244762"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="ComboBox">
    <Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="Background" Value="#112031"/><Setter Property="BorderBrush" Value="#52708A"/>
    <Setter Property="MinHeight" Value="34"/><Setter Property="MaxDropDownHeight" Value="340"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBox">
      <Grid>
        <ToggleButton x:Name="toggle" Focusable="False" ClickMode="Press" IsChecked="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}">
          <ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border x:Name="box" Background="#112031" BorderBrush="#52708A" BorderThickness="1" CornerRadius="4"><TextBlock Text="⌄" Foreground="#A8C9E6" HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,9,0"/></Border>
            <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="BorderBrush" Value="#94C9F0"/></Trigger></ControlTemplate.Triggers>
          </ControlTemplate></ToggleButton.Template>
        </ToggleButton>
        <ContentPresenter IsHitTestVisible="False" Margin="8,4,26,4" HorizontalAlignment="Center" VerticalAlignment="Center" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
        <Popup x:Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False" PopupAnimation="Fade">
          <Border Background="#112031" BorderBrush="#52708A" BorderThickness="1" MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}">
            <ScrollViewer MaxHeight="{TemplateBinding MaxDropDownHeight}" CanContentScroll="True"><ItemsPresenter/></ScrollViewer>
          </Border>
        </Popup>
      </Grid>
      <ControlTemplate.Triggers><Trigger Property="IsEnabled" Value="False"><Setter TargetName="toggle" Property="Opacity" Value=".45"/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="CheckBox"><Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="HorizontalAlignment" Value="Center"/><Setter Property="VerticalContentAlignment" Value="Center"/></Style>
  <Style TargetType="TabControl">
    <Setter Property="Background" Value="#111C29"/><Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="TabControl">
      <Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="20"/><RowDefinition Height="*"/></Grid.RowDefinitions>
        <UniformGrid Rows="1" IsItemsHost="True"/>
        <ContentPresenter Grid.Row="2" x:Name="PART_SelectedContentHost" ContentSource="SelectedContent"/>
      </Grid>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="TabItem">
    <Setter Property="Foreground" Value="#EDF4FB"/><Setter Property="Margin" Value="10,0"/><Setter Property="Padding" Value="8,8"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="TabItem">
      <Border x:Name="header" Background="#1C2B3B" BorderBrush="#35485D" BorderThickness="1" CornerRadius="5" Padding="{TemplateBinding Padding}" MinHeight="38">
        <ContentPresenter ContentSource="Header" HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="header" Property="BorderBrush" Value="#94C9F0"/></Trigger>
        <Trigger Property="IsSelected" Value="True"><Setter TargetName="header" Property="Background" Value="#244762"/><Setter TargetName="header" Property="BorderBrush" Value="#94C9F0"/></Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="header" Property="BorderBrush" Value="White"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="Slider"><Setter Property="VerticalAlignment" Value="Center"/><Setter Property="MinHeight" Value="34"/></Style>
</ResourceDictionary>
""");
        window.Resources.MergedDictionaries.Add(dictionary);
    }
}
