using UnityEngine;

namespace PupsGame
{
    internal sealed class TardisScrewdriver
    {
        private const float Recharge = 180f;
        private float readyAt = Time.time + Recharge;
        private GUIStyle label;

        internal bool TryUse()
        {
            if (Time.time < readyAt)
                return false;

            readyAt = Time.time + Recharge;
            return true;
        }

        internal void Draw(Rect rect, Vector2 pointer, Font font)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(readyAt - Time.time));
            bool ready = seconds == 0;
            var previous = GUI.color;
            GUI.color = ready && rect.Contains(pointer) ? new Color(.24f, .43f, .39f)
                : ready ? new Color(.15f, .31f, .29f) : new Color(.24f, .19f, .17f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;

            label ??= new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter
            };
            label.normal.textColor = ready ? new Color(.49f, .98f, .87f) : new Color(.77f, .70f, .61f);
            string title = ready ? "Звуковая отвёртка — пропустить"
                : $"Звуковая отвёртка   {seconds / 60}:{seconds % 60:00}";
            GUI.Label(rect, title, label);
        }
    }
}
