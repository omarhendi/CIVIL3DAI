using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Windows;
using CivilAI.Workspace;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

[assembly: ExtensionApplication(typeof(CivilAI.Plugin))]
[assembly: CommandClass(typeof(CivilAI.Plugin))]

namespace CivilAI;

public sealed partial class Plugin : IExtensionApplication
{
    private const string AgentHostName = "AutoCAD 2026";
    private static PaletteSet? palette;
    private static InspectorPanel? panel;
    private static WorkspaceControl? workspace;
    private static (Document Document, DrawingTask Task, double Meters, long QueuedAt)? pendingDistance;
    private static string? GetAgentEntityName(DBObject entity) => null;

    public void Initialize()
    {
        Application.DocumentManager.DocumentActivated += Changed;
        Application.DocumentManager.DocumentToBeDestroyed += Changed;
    }

    private static void Changed(object sender, DocumentCollectionEventArgs args) => workspace?.ResetAgentContext();

    public void Terminate()
    {
        Application.DocumentManager.DocumentActivated -= Changed;
        Application.DocumentManager.DocumentToBeDestroyed -= Changed;
        workspace?.Dispose();
        palette?.Dispose();
        workspace = null;
        palette = null;
        panel = null;
    }

    [CommandMethod("CADAI", CommandFlags.Modal)]
    public void Open()
    {
        if (palette is null)
        {
            panel = new InspectorPanel(() => Task.CompletedTask);
            workspace = new WorkspaceControl(panel, () => Task.FromResult<DrawingSnapshot?>(null),
                storage: new WorkspaceStore(System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CadAI", "AutoCAD")),
                agentTool: ExecuteAgentTool, hostLabel: AgentHostName);
            palette = new PaletteSet("CAD AI · AutoCAD", new Guid("AB59B7F7-EEB2-4897-A58D-EF3C0F4DB274"))
            {
                Style = PaletteSetStyles.ShowAutoHideButton | PaletteSetStyles.ShowCloseButton | PaletteSetStyles.ShowPropertiesMenu,
                MinimumSize = new System.Drawing.Size(440, 600),
                Size = new System.Drawing.Size(640, 800),
                KeepFocus = true,
                DockEnabled = DockSides.Left | DockSides.Right
            };
            palette.AddVisual("Agent", workspace);
        }
        palette.Visible = true;
    }
}
