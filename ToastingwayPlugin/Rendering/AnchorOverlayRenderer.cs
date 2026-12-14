using System.Numerics;

using Dalamud.Bindings.ImGui;

using Toastingway.Enums;
using Toastingway.Managers;

namespace Toastingway.Rendering;

public sealed class AnchorOverlayRenderer(Configuration configuration, NotifierManager notifierManager)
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

        var anchor = configuration.Anchor;
        var resolvedPos = ToastLayoutCalculator.ResolveAnchorPosition(anchor);
        var boxSize = Vector2.Max(ToastLayoutCalculator.GetScaledCardSize(anchor), new Vector2(250f, 58f));

        ImGui.SetNextWindowPos(resolvedPos, this.forceSyncPos ? ImGuiCond.Always : ImGuiCond.Appearing);
        ImGui.SetNextWindowSize(boxSize, ImGuiCond.Always);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0.10f, 0.14f, 0.22f, 0.88f));
        ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.88f, 0.73f, 0.34f, 0.95f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1.5f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 6f));

        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar |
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
                    configuration.Save();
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
                notifierManager.SpawnTestToasts();
            }

            ImGui.SameLine();

            if (ImGui.SmallButton("Lock"))
            {
                this.IsUnlocked = false;
                configuration.Save();
            }
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(2);

        this.forceSyncPos = false;
    }
}
