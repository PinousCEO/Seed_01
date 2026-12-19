#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace SevenBells
{
    internal static class BelfryRoundRegression
    {
        [MenuItem("Seven Bells/검증/종탑의 새 방과 그림자 봉인")]
        internal static void Run()
        {
            var battle = new BellBattle(0, 117, dungeon: Belfry.Mode);
            battle.foes.Clear();
            for (int cell = 0; cell < RuneBoard.Count; cell++)
            {
                int row = cell / RuneBoard.Width, column = cell % RuneBoard.Width;
                battle.board.runes[cell] = new Rune((column + 2 * row) % 5);
            }
            // This pattern has no match-producing swap until a star is placed in the top row.
            if (battle.board.HasMove()) throw new InvalidOperationException("Unexpected move on fixture board");
            int star = (RuneBoard.Height - 1) * RuneBoard.Width;
            battle.board.runes[star].star = true;
            if (!battle.board.HasMove()) throw new InvalidOperationException("The star should provide a move");
            battle.NextRoom();
            if (!battle.RuneSealed(star) || battle.board.CanSwap(star, star + 1) || !battle.board.HasMove())
                throw new InvalidOperationException("The new shadow should block the star and leave a playable board");
            battle.pinUses = 1;
            if (battle.TryPinRune(star).GetAwaiter().GetResult() || battle.pinUses != 1)
                throw new InvalidOperationException("A sealed socket consumed a pin");
            Debug.Log("PASS Belfry room deployment, legal move and sealed pin");
        }
    }
}
#endif
