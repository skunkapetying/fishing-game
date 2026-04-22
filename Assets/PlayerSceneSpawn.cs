using UnityEngine;

public class PlayerSceneSpawn : MonoBehaviour
{
    public string defaultSpawnId = "Default";

    void Start()
    {
        MoveToSpawnPoint();
    }

    void MoveToSpawnPoint()
    {
        string targetSpawnId = string.IsNullOrWhiteSpace(SceneTransitionState.NextSpawnId)
            ? defaultSpawnId
            : SceneTransitionState.NextSpawnId;

        SceneSpawnPoint[] spawnPoints = FindObjectsByType<SceneSpawnPoint>(FindObjectsSortMode.None);

        foreach (SceneSpawnPoint spawnPoint in spawnPoints)
        {
            if (spawnPoint.spawnId != targetSpawnId)
            {
                continue;
            }

            transform.position = spawnPoint.transform.position;
            SceneTransitionState.NextSpawnId = null;
            return;
        }

        SceneTransitionState.NextSpawnId = null;
    }
}
