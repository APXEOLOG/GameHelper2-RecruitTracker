// <copyright file="RecruitTrackerSettings.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace RecruitTracker
{
    using System.Numerics;
    using GameHelper.Plugin;

    /// <summary>
    ///     <see cref="RecruitTrackerCore" /> settings.
    /// </summary>
    public sealed class RecruitTrackerSettings : IPSettings
    {
        /// <summary>Show the window while the atlas is open.</summary>
        public bool ShowWindow = true;

        /// <summary>Write the soldier type on each outpost on the atlas.</summary>
        public bool ShowLabels = true;

        /// <summary>Only label outposts of starred types.</summary>
        public bool LabelStarredOnly = false;

        /// <summary>Leave completed outposts out of the window and the labels.</summary>
        public bool HideCompleted = true;

        /// <summary>Only list starred types in the window.</summary>
        public bool StarredOnly = false;

        /// <summary>Distance between the outpost's centre and the label, in pixels at 1440p.</summary>
        public int LabelOffsetY = 18;

        /// <summary>Colour of labels on starred types, and of the route.</summary>
        public Vector4 StarColor = new(1f, 0.8f, 0.2f, 1f);

        /// <summary>Starred soldiers, by displayed name.</summary>
        public HashSet<string> Starred = new(StringComparer.Ordinal);
    }
}
