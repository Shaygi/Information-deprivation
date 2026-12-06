
using System;
using System.Text.RegularExpressions;

public static class Counterbalancing
{
    private static readonly ExperimentCondition[][] Orders =
    {
        new[]
        {
            ExperimentCondition.A,
            ExperimentCondition.B,
            ExperimentCondition.C
        },

        new[]
        {
            ExperimentCondition.A,
            ExperimentCondition.C,
            ExperimentCondition.B
        },

        new[]
        {
            ExperimentCondition.B,
            ExperimentCondition.A,
            ExperimentCondition.C
        },

        new[]
        {
            ExperimentCondition.B,
            ExperimentCondition.C,
            ExperimentCondition.A
        },

        new[]
        {
            ExperimentCondition.C,
            ExperimentCondition.A,
            ExperimentCondition.B
        },

        new[]
        {
            ExperimentCondition.C,
            ExperimentCondition.B,
            ExperimentCondition.A
        }
    };

    public static ExperimentCondition[] GetOrder(string participantId)
    {
        if (string.IsNullOrWhiteSpace(participantId))
        {
            throw new ArgumentException(
                "Participant ID darf nicht leer sein."
            );
        }

        string normalizedId = participantId.Trim().ToUpperInvariant();

        Match match = Regex.Match(
            normalizedId,
            @"^P([0-9]+)$"
        );

        if (!match.Success ||
            !int.TryParse(match.Groups[1].Value, out int participantNumber) ||
            participantNumber < 1)
        {
            throw new ArgumentException(
                "Ungültige Participant ID. Erwartetes Format: P001."
            );
        }

        int orderIndex = (participantNumber - 1) % Orders.Length;

        return (ExperimentCondition[])Orders[orderIndex].Clone();
    }

    public static int GetOrderNumber(string participantId)
    {
        if (string.IsNullOrWhiteSpace(participantId))
        {
            throw new ArgumentException(
                "Participant ID darf nicht leer sein."
            );
        }

        string normalizedId = participantId.Trim().ToUpperInvariant();

        Match match = Regex.Match(
            normalizedId,
            @"^P([0-9]+)$"
        );

        if (!match.Success ||
            !int.TryParse(match.Groups[1].Value, out int participantNumber) ||
            participantNumber < 1)
        {
            throw new ArgumentException(
                "Ungültige Participant ID. Erwartetes Format: P001."
            );
        }

        return ((participantNumber - 1) % Orders.Length) + 1;
    }
}
