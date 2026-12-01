using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    public static class AugmentUnlocks
    {
        public static IReadOnlyList<int> FirstDraft { get; } = Array.AsReadOnly(new[] {0, 98, 99});
        // Row zero is the starting pool. Each later row is one region's first-clear reward.
        // Values are the permanent BellCodex IDs also used by the discovery journal.
        static readonly int[][] chapters={
            new[] {0, 1, 36, 24, 25, 40, 17, 22, 43, 54, 65, 73, 88, 98, 99, 102},
            new[] {6, 7, 37, 55},
            new[] {2, 3, 42, 44},
            new[] {9, 11, 52, 53},
            new[] {12, 13, 38, 63, 100},
            new[] {8, 10, 56, 57},
            new[] {18, 19, 39, 72},
            new[] {14, 15, 62, 67, 92},
            new[] {30, 31, 41, 101},
            new[] {20, 21, 74, 75},
            new[] {26, 27, 82, 83, 86},
            new[] {4, 5, 45, 46},
            new[] {23, 76, 77, 93},
            new[] {16, 64, 66, 94},
            new[] {32, 33, 68, 69, 90},
            new[] {28, 78, 79, 95},
            new[] {47, 48, 58, 59, 70},
            new[] {60, 61, 80, 81},
            new[] {29, 84, 85, 87},
            new[] {34, 49, 50, 96, 89},
            new[] {35, 51, 71, 91, 97},
        };
        static readonly int[] requiredChapter=BuildIndex();

        static int[] BuildIndex()
        {
            if(chapters.Length!=RaidCodex.Routes.Length+1)throw new InvalidOperationException("Missing expedition unlock tier.");
            var index=Enumerable.Repeat(-1,BellCodex.Names.Length).ToArray();
            for(int chapter=0;chapter<chapters.Length;chapter++)
                foreach(int card in chapters[chapter])
                {
                    if(card<0 || card>=index.Length || index[card]>=0)throw new InvalidOperationException("Invalid or duplicate augment ID: "+card);
                    index[card]=chapter;
                }
            if(index.Contains(-1))throw new InvalidOperationException("Augment missing from the unlock schedule.");
            return index;
        }

        public static int RequiredChapter(int card) => requiredChapter[card];
        public static IReadOnlyList<int> AtChapter(int chapter) => chapters[chapter];
        public static int AvailableCount(int progress) => requiredChapter.Count(chapter=>chapter<=progress);
    }
}
