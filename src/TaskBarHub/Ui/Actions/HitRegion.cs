using SFML.Graphics;

namespace TaskBarHub.Ui.Actions;

public readonly record struct HitRegion(FloatRect Bounds, UiAction Action);
