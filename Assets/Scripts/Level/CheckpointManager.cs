using UnityEngine;

/// <summary>
/// Guarda la posición de reaparición activa. Comienza en el Punto A
/// y se actualiza cada vez que el pudú enciende una fogata (checkpoint).
/// </summary>
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [Tooltip("Punto A: posición inicial del nivel.")]
    public Transform startPoint;

    public Vector3 CurrentSpawnPoint { get; private set; }
    public Checkpoint CurrentCheckpoint { get; private set; }
    public int ActivatedCount { get; private set; }

    void Awake()
    {
        Instance = this;
        CurrentSpawnPoint = startPoint != null ? startPoint.position : Vector3.zero;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Registra un nuevo checkpoint. Devuelve true si es nuevo.</summary>
    public bool SetCheckpoint(Checkpoint checkpoint)
    {
        if (checkpoint == CurrentCheckpoint) return false;
        CurrentCheckpoint = checkpoint;
        CurrentSpawnPoint = checkpoint.SpawnPosition;
        ActivatedCount++;
        return true;
    }
}
