using System;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Wino.Mail.WinUI.Helpers;

/// <summary>
/// Backdrop brush with configurable Gaussian blur radius and tint overlay.
/// Unlike AcrylicBrush (fixed 30px blur), this uses the Composition API
/// to allow any blur radius — used by Classic theme for its frosted glass effect.
/// </summary>
public partial class CustomBackdropBrush : XamlCompositionBrushBase
{
    public float BlurAmount { get; set; } = 5f;
    public Color TintColor { get; set; } = Color.FromArgb(255, 16, 16, 16);
    public double TintOpacity { get; set; } = 0.88;

    protected override void OnConnected()
    {
        if (CompositionBrush != null) return;

        var compositor = CompositionTarget.GetCompositorForCurrentThread();

        var blurEffect = new GaussianBlurEffect
        {
            BlurAmount = Math.Max(0, BlurAmount),
            BorderMode = EffectBorderMode.Hard,
            Source = new CompositionEffectSourceParameter("backdrop")
        };

        var tintAlpha = (byte)(Math.Clamp(TintOpacity, 0, 1) * 255);
        var tintEffect = new ColorSourceEffect
        {
            Color = Color.FromArgb(tintAlpha, TintColor.R, TintColor.G, TintColor.B)
        };

        var composite = new CompositeEffect
        {
            Mode = Microsoft.Graphics.Canvas.CanvasComposite.SourceOver
        };
        composite.Sources.Add(blurEffect);
        composite.Sources.Add(tintEffect);

        var factory = compositor.CreateEffectFactory(composite);
        var effectBrush = factory.CreateBrush();
        effectBrush.SetSourceParameter("backdrop", compositor.CreateBackdropBrush());

        CompositionBrush = effectBrush;
    }

    protected override void OnDisconnected()
    {
        CompositionBrush?.Dispose();
        CompositionBrush = null;
    }
}
