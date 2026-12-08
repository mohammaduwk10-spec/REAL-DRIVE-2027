using UnityEngine;
using UnityEngine.UI;

namespace RealDrive
{
    /// <summary>Checkpoint-based sprint race flow with live position and wrong-way feedback.</summary>
    public sealed class RaceManager : MonoBehaviour
    {
        public Text statusText;
        public Text timerText;
        public Text checkpointText;
        public Text positionText;
        public Text warningText;
        public Text challengeText;
        public Text pickupText;
        float pickupMessageTimer;
        public CareerProgression career;
        public Transform finishLine;
        public Transform player;
        public Transform[] checkpoints;
        public Transform[] opponents;
        [Min(2f)] public float finishDistance = 12f;
        [Min(2f)] public float checkpointDistance = 10f;
        [Min(0f)] public float countdownSeconds = 3f;

        bool raceStarted;
        bool finished;
        float elapsed;
        float countdown;
        int nextCheckpoint;
        int playerProgress;
        int[] opponentProgress;

        void Start()
        {
            countdown = countdownSeconds;
            opponentProgress = opponents == null ? new int[0] : new int[opponents.Length];
            SetAllVehiclesEnabled(false);
            if (statusText != null) statusText.text = "استعد";
            if (challengeText != null) challengeText.text = "CHALLENGE  •  FINISH TOP 2  +150  |  UNDER 150s  +150";
            UpdateCheckpointLabel();
        }

        void Update()
        {
            if (pickupMessageTimer > 0f)
            {
                pickupMessageTimer -= Time.deltaTime;
                if (pickupMessageTimer <= 0f && pickupText != null) pickupText.text = "";
            }
            if (finished) return;
            if (!raceStarted)
            {
                countdown -= Time.deltaTime;
                if (statusText != null)
                    statusText.text = countdown > 0f ? Mathf.CeilToInt(countdown).ToString() : "انطلق!";
                if (countdown <= 0f)
                {
                    raceStarted = true;
                    SetAllVehiclesEnabled(true);
                }
                return;
            }

            elapsed += Time.deltaTime;
            if (timerText != null) timerText.text = FormatTime(elapsed);

            UpdateCheckpointProgress();
            UpdateOpponentProgress();
            UpdateRacePosition();
            UpdateWrongWayWarning();

            bool allCheckpointsPassed = checkpoints == null || checkpoints.Length == 0 || nextCheckpoint >= checkpoints.Length;
            if (allCheckpointsPassed && player != null && finishLine != null &&
                Vector3.Distance(player.position, finishLine.position) <= finishDistance)
            {
                finished = true;
                SetAllVehiclesEnabled(false);
                if (career == null) career = FindObjectOfType<CareerProgression>();
                int finishingPlace = GetPlayerPlace();
                int challengeBonus = 0;
                if (finishingPlace <= 2) challengeBonus += 150;
                if (elapsed <= 150f) challengeBonus += 150;
                if (career != null) career.CompleteRace(elapsed, finishingPlace, challengeBonus);
                if (challengeText != null)
                    challengeText.text = "CHALLENGE COMPLETE  •  BONUS +" + challengeBonus;
                CinematicRaceDirector director = FindObjectOfType<CinematicRaceDirector>();
                if (director != null) director.PlayFinishBeat();
                if (statusText != null) statusText.text = "وصلت لخط النهاية!";
                if (warningText != null) warningText.text = "";
            }
        }

        void SetAllVehiclesEnabled(bool enabled)
        {
            CarController[] vehicles = FindObjectsOfType<CarController>();
            for (int i = 0; i < vehicles.Length; i++)
                if (vehicles[i] != null) vehicles[i].SetRaceEnabled(enabled);
        }

        public void ShowPickupMessage(string message)
        {
            if (pickupText == null) return;
            pickupText.text = message;
            pickupMessageTimer = 2.2f;
        }

        void UpdateCheckpointProgress()
        {
            if (player == null || checkpoints == null || nextCheckpoint >= checkpoints.Length) return;
            Transform target = checkpoints[nextCheckpoint];
            if (target == null) { nextCheckpoint++; UpdateCheckpointLabel(); return; }

            if (Vector3.Distance(player.position, target.position) <= checkpointDistance)
            {
                nextCheckpoint++;
                playerProgress = nextCheckpoint;
                UpdateCheckpointLabel();
                if (statusText != null) statusText.text = "نقطة تفتيش!";
            }
        }

        void UpdateCheckpointLabel()
        {
            if (checkpointText == null) return;
            int total = checkpoints == null ? 0 : checkpoints.Length;
            checkpointText.text = "CHECKPOINT  " + Mathf.Min(nextCheckpoint, total) + "/" + total;
        }

        void UpdateOpponentProgress()
        {
            if (opponents == null || checkpoints == null || checkpoints.Length == 0) return;
            if (opponentProgress == null || opponentProgress.Length != opponents.Length)
                opponentProgress = new int[opponents.Length];

            for (int i = 0; i < opponents.Length; i++)
            {
                Transform racer = opponents[i];
                if (racer == null) continue;

                // Progress is sequential and monotonic: an AI cannot jump backward
                // simply because another checkpoint happens to be geometrically closer.
                int guard = 0;
                while (opponentProgress[i] < checkpoints.Length && guard++ < checkpoints.Length)
                {
                    Transform target = checkpoints[opponentProgress[i]];
                    if (target == null)
                    {
                        opponentProgress[i]++;
                        continue;
                    }
                    if (Vector3.Distance(racer.position, target.position) > checkpointDistance) break;
                    opponentProgress[i]++;
                }
            }
        }

        void UpdateRacePosition()
        {
            if (positionText == null || player == null) return;
            float playerScore = ProgressScore(player, nextCheckpoint);
            int place = 1;
            int total = 1;
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    if (opponents[i] == null) continue;
                    total++;
                    int progress = opponentProgress != null && i < opponentProgress.Length ? opponentProgress[i] : 0;
                    float opponentScore = ProgressScore(opponents[i], progress);
                    if (opponentScore > playerScore) place++;
                }
            }
            positionText.text = place.ToString("0") + " / " + total.ToString("0");
        }

        float ProgressScore(Transform racer, int checkpointIndex)
        {
            if (racer == null) return float.MinValue;
            if (checkpoints == null || checkpoints.Length == 0)
                return finishLine == null ? 0f : -Vector3.Distance(racer.position, finishLine.position);

            Transform target = checkpointIndex < checkpoints.Length ? checkpoints[checkpointIndex] : finishLine;
            float distance = target == null ? 0f : Vector3.Distance(racer.position, target.position);
            // A completed checkpoint is worth substantially more than proximity
            // to a later checkpoint, preventing unstable position swaps.
            return checkpointIndex * 10000f - distance;
        }

        int GetPlayerPlace()
        {
            if (player == null) return 3;
            float playerScore = ProgressScore(player, nextCheckpoint);
            int place = 1;
            if (opponents != null)
            {
                for (int i = 0; i < opponents.Length; i++)
                {
                    if (opponents[i] == null) continue;
                    int progress = opponentProgress != null && i < opponentProgress.Length ? opponentProgress[i] : 0;
                    if (ProgressScore(opponents[i], progress) > playerScore) place++;
                }
            }
            return place;
        }

        void UpdateWrongWayWarning()
        {
            if (warningText == null || player == null || checkpoints == null || nextCheckpoint >= checkpoints.Length)
            {
                if (warningText != null) warningText.text = "";
                return;
            }
            Transform target = checkpoints[nextCheckpoint];
            if (target == null) return;
            Vector3 toTarget = target.position - player.position;
            toTarget.y = 0f;
            Vector3 forward = player.forward;
            forward.y = 0f;
            bool wrongWay = toTarget.sqrMagnitude > 1f && Vector3.Dot(forward.normalized, toTarget.normalized) < -0.25f;
            warningText.text = wrongWay ? "WRONG WAY" : "";
            warningText.color = new Color(1f, .22f, .12f);
        }

        static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            return minutes.ToString("00") + ":" + (seconds % 60f).ToString("00.0");
        }
    }
}
