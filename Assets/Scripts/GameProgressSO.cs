using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameProgressSO", menuName = "Game/GameProgressSO")]
public class GameProgressSO : ScriptableObject
{
    public int highestUnlockedLevel;
    public List<string> levelCompleted = new List<string>();
    public int totalKills;
    public bool wasInLevel;

    public GameProgressSaveData ToSaveData()
    {
        return new GameProgressSaveData
        {
            highestUnlockedLevel = highestUnlockedLevel,
            levelCompleted = new List<string>(levelCompleted),
            totalKills = totalKills,
            wasInLevel = wasInLevel
        };
    }

    public void FromSaveData(GameProgressSaveData data)
    {
        if (data == null)
            return;

        highestUnlockedLevel = data.highestUnlockedLevel;
        levelCompleted = data.levelCompleted != null ? new List<string>(data.levelCompleted) : new List<string>();
        totalKills = data.totalKills;
        wasInLevel = data.wasInLevel;
    }
}
