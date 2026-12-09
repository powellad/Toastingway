using System.Numerics;

using Dalamud.Bindings.ImGui;

using Toastingway.Enums;

namespace Toastingway.Rendering;

public sealed class AnchorOverlayRenderer
{
    private bool forceSyncPos;

    public bool IsUnlocked { get; set; }

    public void RequestPositionSync()
    {
        this.forceSyncPos = true;
    }

    public void Draw()
    {
        if (!this.IsUnlocked)
        {
            return;
        }

        var config = Service.Configuration;
        var anchor = config.Anchor;
        var resolvedPos = CardToastManager.ResolveAnchorPosition(anchor);
        var scale = Math.Clamp(anchor.Scale, 0.5f, 2.5f);
        var boxSize = Vector2.Max(anchor.CardSize * scale, new Vector2(250f, 58f));

        ImGui.SetNextWindowPos(resolvedPos, this.forceSyncPos ? ImGuiCond.Always : ImGuiCond.Appearing);
        ImGui.SetNextWindowSize(boxSize, ImGuiCond.Always);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0.10f, 0.14f, 0.22f, 0.88f));
        ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.88f, 0.73f, 0.34f, 0.95f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1.5f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 6f));

        var flags = ImGuiWindowFlags.NoTitleBar |
                    ImGuiWindowFlags.NoResize |
                    ImGuiWindowFlags.NoCollapse |
                    ImGuiWindowFlags.NoScrollbar |
                    ImGuiWindowFlags.NoSavedSettings;

        if (ImGui.Begin("##ToastingwayAnchor", flags))
        {
            var winPos = ImGui.GetWindowPos();
            if (Vector2.DistanceSquared(winPos, anchor.Position) > 0.5f)
            {
                anchor.Position = winPos;
                if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
                {
                    config.Save();
                }
            }

            var arrow = anchor.Growth switch
            {
                GrowthDirection.Down => "v",
                _ => "^",
            };

            ImGui.TextUnformatted($"Toast Anchor [{arrow} {anchor.Growth}] ({winPos.X:F0}, {winPos.Y:F0})");

            if (ImGui.SmallButton("Test"))
            {
                Service.CardToastManager.SpawnTestToasts();
            }

            ImGui.SameLine();

            if (ImGui.SmallButton("Lock"))
            {
                this.IsUnlocked = false;
                config.Save();
            }
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);

        this.forceSyncPos = false;
    }
}
