using UnityEngine;
using TMPro;

namespace Karkas.World
{
    /// <summary>Герой лежит на земле. Пробел, E или WASD — встать.</summary>
    public class GroundStart : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] GameObject introRoot;
        [SerializeField] TMP_Text introText;
        [SerializeField] string body = "Грязь, кровь, убитое чудище";
        [SerializeField] string hint = "Пробел, E или WASD — встать";

        bool done;

        void Awake()
        {
            if (player == null)
                player = FindFirstObjectByType<FirstPersonController>();
            if (introText != null)
                introText.text = body + "\nПробел, E или WASD — встать";
            if (introRoot != null)
                introRoot.SetActive(player == null || !player.IsStanding);
        }

        void Update()
        {
            if (done)
                return;
            if (player != null && player.IsStanding)
            {
                Finish();
                return;
            }

            if (GameplayLock.IsLocked)
                return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || WantsWalk())
            {
                if (player != null)
                    player.StandUp();
                Finish();
            }
        }

        static bool WantsWalk()
        {
            return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A)
                || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D)
                || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.LeftArrow)
                || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.RightArrow);
        }

        void Finish()
        {
            done = true;
            if (introRoot != null)
                introRoot.SetActive(false);
        }
    }
}
