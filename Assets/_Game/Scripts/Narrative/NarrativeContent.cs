using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Border Isolation/Narrative Content")]
public sealed class NarrativeContent : ScriptableObject
{
    [Serializable]
    internal sealed class DayStory
    {
        public string title;
        [TextArea(2, 4)] public string opening;
        [TextArea(2, 4)] public string completion;
    }

    [Serializable]
    public sealed class Ending
    {
        public string title;
        [TextArea(4, 9)] public string story;
    }

    [SerializeField] private string sender = "Humanitarian Response Network";
    [SerializeField, Min(1f)] private float displaySeconds = 10f;
    [SerializeField] private DayStory[] days =
    {
        new DayStory
        {
            title = "Containment",
            opening = "Checkpoint 07, you are cleared to begin screening. Keep the refugees safe and report any suspected infection.",
            completion = "Good work completing your first shift. The research team is requesting additional funding. Every contribution brings us closer to a vaccine."
        },
        new DayStory
        {
            title = "Deterioration",
            opening = "We've lost contact with the northern evacuation centre. Reports suggest the infection is changing.",
            completion = "Some carriers are showing no visible injuries. Acquire a medical scanner before tomorrow's arrivals if funding permits."
        },
        new DayStory
        {
            title = "Last Hope",
            opening = "This is our final day of emergency support. The researchers are close to a breakthrough. We need you to finish this.",
            completion = "Checkpoint 07, today's screenings are complete. Return to the terminal to file your final report."
        }
    };

    [SerializeField, TextArea] private string scannerOwnedCompletion = "Some carriers are showing no visible injuries. Use your medical scanner during tomorrow's inspections.";
    [SerializeField, TextArea] private string researchComplete = "We've done it. The experimental vaccine is ready. Complete your remaining duties and prepare the camp for distribution.";
    [SerializeField, TextArea] private string breach = "Containment breach reported. Medical personnel are responding. Camp stability has been compromised.";

    [SerializeField] private Ending victory = new Ending
    {
        title = "A Second Chance",
        story = "Against all odds, Checkpoint 07 remained operational.\n\nThe research team successfully completed the experimental vaccine. For the first time since the outbreak began, humanity has a reason to hope.\n\nYour decisions saved lives. The fight is far from over, but today, humanity has a second chance."
    };
    [SerializeField] private Ending collapse = new Ending
    {
        title = "Containment Lost",
        story = "The camp could no longer contain the growing crisis.\n\nAs supplies dwindled and infection spread, the remaining refugees were forced to abandon their sanctuary.\n\nCheckpoint 07 has fallen."
    };
    [SerializeField] private Ending unfinished = new Ending
    {
        title = "Out of Time",
        story = "Emergency support has been withdrawn.\n\nWithout sufficient funding, the research team was unable to complete the vaccine. The camp's future remains uncertain.\n\nHumanity's search for a cure continues."
    };
    [SerializeField] private Ending casualty = new Ending
    {
        title = "Another Casualty",
        story = "You ventured beyond the protection of the checkpoint and never returned.\n\nWithout its quarantine officer, the camp has lost one of its last lines of defence.\n\nYour story ends here."
    };

    internal string Sender => sender;
    internal float DisplaySeconds => displaySeconds;
    internal string ScannerOwnedCompletion => scannerOwnedCompletion;
    internal string ResearchComplete => researchComplete;
    internal string Breach => breach;
    internal DayStory GetDay(int number) => number > 0 && number <= days.Length ? days[number - 1] : null;

    public Ending GetEnding(CampEnding reason) => reason switch
    {
        CampEnding.VaccineReady => victory,
        CampEnding.CampCollapse => collapse,
        CampEnding.UnfinishedResearch => unfinished,
        CampEnding.PlayerDeath => casualty,
        _ => null
    };
}
