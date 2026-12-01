namespace PenumbraOrganizer.Plugin.Organizer.Classification;

/// <summary>How a mod's title is used to classify it as an NPC. Decided at scan time.</summary>
public enum NpcNameMatchMode
{
    /// <summary>The title match runs before any content evidence and beats it (the behavior before this setting).</summary>
    First = 0,

    /// <summary>
    /// Content decides first. The title only applies where content found nothing or only Skin, and it refines the
    /// sub-category of a structural NPC result. The default.
    /// </summary>
    AfterContent = 1,

    /// <summary>The title is never used.</summary>
    Off = 2,
}
