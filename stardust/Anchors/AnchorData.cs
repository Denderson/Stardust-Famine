using static Pom.Pom;
using static Stardust.Plugin;
using static Stardust.Enums;
using Stardust.SaveFile;

namespace Stardust.Anchors;

public class AnchorData : ManagedData
{
    public AnchorData(PlacedObject po) : base(po, [])
    {

    }
    [StringField("Name", "Anchor Name", "Name: ")]
    public string name;

    [EnumField<AnchorID>("Type", AnchorID.None)]
    public AnchorID type;

    public bool Active(RainWorldGame game)
    {
        return Active(game, type);
    }

    public static bool Active(RainWorldGame game, AnchorID type)
    {
        return true;


        if (game == null || !game.IsStorySession) return false;

        DeathPersistentSaveData data = game?.GetStorySession?.saveState?.deathPersistentSaveData;

        if (data == null) return false;

        bool active = !data.GetAnchorMeeting(type);
        Log.LogMessage($"Anchor {type} active: {active}");
        return active;
    }
}