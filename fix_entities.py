#!/usr/bin/env python3
# Fix XAML ampersand entities

entity = chr(38) + 'amp;'

content = '''<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:effects="clr-namespace:OpenUtau.Effects.Controls"
             x:Class="OpenUtau.Effects.Views.EffectsDemoView"
             x:DataType="vm:EffectsDemoViewModel"
             xmlns:vm="clr-namespace:OpenUtau.Effects.ViewModels">

    <ScrollViewer>
        <StackPanel Margin="20" Spacing="20">
            <TextBlock Text="MaskedContent Effects Demo" FontSize="28" FontWeight="Bold" HorizontalAlignment="Center" Margin="0,0,0,20"/>
            
            <TextBlock Text="Run the app to see live effects. This demo view shows the API structure." 
                       FontSize="14" Foreground="Gray" HorizontalAlignment="Center" TextWrapping="Wrap" MaxWidth="600" Margin="0,0,0,20"/>

            <!-- デモ1: 基本マスク -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="1. Basic Masks (create in code)" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="ShapeMask, GradientMask, TextMask, ImageMask, CompositeMask, FeatheredMask, InvertMask" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- デモ2: カラーエフェクト -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="2. Color Effects" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="ColorMatrixEffect (HueRotate, Saturation, BrightnessContrast), HSL, GradientMap, Posterize, Threshold" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- デモ3: ブラー・歪み -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="3. Blur ''' + entity + ''' Distort" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="GaussianBlur, MotionBlur, MeshWarp (Sine/Ripple/Twist), Ripple, PerspectiveTransform" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- デモ4: 光学効果 -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="4. Light ''' + entity + ''' Shadow" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="Glow, DropShadow, OuterGlow, InnerGlow, BevelEmboss" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- デモ5: パイプライン合成 -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="5. Effect Pipelines" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="EffectPipeline with mix/blend support, chaining multiple effects" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- デモ6: マスク+エフェクト組み合わせ -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10">
                <TextBlock Text="6. Mask ''' + entity + ''' Effect Combos" FontSize="18" FontWeight="SemiBold" Margin="0,0,0,10"/>
                <TextBlock Text="Any mask + any effect combination, animated parameters supported" 
                           FontSize="12" Foreground="Gray" TextWrapping="Wrap" MaxWidth="600"/>
            </Border>

            <!-- API Usage Example -->
            <Border BorderBrush="Gray" BorderThickness="1" CornerRadius="8" Padding="10" Background="#1E1E1E">
                <TextBlock Text="C# Usage Example:" FontSize="16" FontWeight="SemiBold" Margin="0,0,0,10" Foreground="#4ECDC4"/>
                <TextBlock FontFamily="Consolas" FontSize="12" Foreground="#CCC" TextWrapping="Wrap" Text="
// Create mask
var mask = new CompositeMask {
    Mode = MaskCombineMode.Intersect,
    Masks = {
        new ShapeMask { Shape = ShapeType.Circle },
        new GradientMask { Type = GradientType.Radial, Stops = { new(Color.White, 0), new(Color.Transparent, 1) } }
    }
};

// Create effects
var pipeline = new EffectPipeline {
    Effects = {
        new GaussianBlurEffect { Radius = 8 },
        new HueSaturationLightnessEffect { Hue = 30, Saturation = 1.5 },
        new GlowEffect { Radius = 15, Color = Colors.Gold, Intensity = 0.8 }
    }
};

// Apply to content
var maskedContent = new MaskedContent {
    Mask = mask,
    Effect = pipeline,
    Content = new Image { Source = myBitmap }
};
"/>
            </Border>
        </StackPanel>
    </ScrollViewer>
</UserControl>'''

# Replace the placeholder with actual entity
content = content.replace("''' + entity + '''", entity)

with open('OpenUtau.Effects/Views/EffectsDemoView.axaml', 'w') as f:
    f.write(content)

print('Done')
print('Literal & count:', content.count('&'))
print('Entity count:', content.count('&'))