using UnityEngine;

namespace PupsGame
{
    internal sealed class MainMenuBackdrop : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private SpriteRenderer bed;
        [SerializeField] private Sprite sleepingHeroine;
        [SerializeField] private Sprite sleepingKurita;

        private void Awake()
        {
            PutSleeper("Ксюша спит", sleepingHeroine, .31f, .10f, 0f, 1f);
            PutSleeper("Курита спит", sleepingKurita, .71f, .43f, 118f, .88f);
        }

        private void LateUpdate()
        {
            Bounds mattress = bed.bounds;
            float halfWidth = view.aspect * view.orthographicSize;
            view.transform.position = new Vector3(mattress.center.x - .45f * halfWidth,
                mattress.center.y + .40f, view.transform.position.z);
        }

        private void PutSleeper(string label, Sprite sprite, float x, float y, float angle, float scale)
        {
            Bounds mattress = bed.bounds;
            var sleeper = new GameObject(label).AddComponent<SpriteRenderer>();
            sleeper.transform.SetParent(transform, false);
            sleeper.transform.position = new Vector3(Mathf.Lerp(mattress.min.x, mattress.max.x, x),
                Mathf.Lerp(mattress.min.y, mattress.max.y, y), 0f);
            sleeper.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            sleeper.transform.localScale = Vector3.one * scale;
            sleeper.sortingOrder = bed.sortingOrder + 1;
            sleeper.sprite = sprite;
        }
    }
}
