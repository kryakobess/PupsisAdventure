using System;
using System.Collections.Generic;
using MinimalChess;
using UnityEngine;
using UnityEngine.InputSystem;
using Color = UnityEngine.Color;
using Result = PupsGame.ChessTournament.Result;

namespace PupsGame
{
    public sealed class ChessTable : Interactable
    {
        [SerializeField] private Texture2D pieces;
        [SerializeField] private AudioClip matchMusic;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private TournamentDialogue[] residentDialogues;
        [SerializeField] private ChessFinale finale;
        [SerializeField] private ChessTardisVisit tardisVisit;
        [SerializeField] private ChessInvestigation investigation;

        private const float Tile = 60f;
        private const float BoardLeft = 45f;
        private const float BoardTop = 90f;
        private const float PanelWidth = 900f;
        private const float PanelHeight = 580f;
        private const float MatchLeft = 570f;
        private static readonly Rect BoardArea = new(BoardLeft, BoardTop, Tile * 8, Tile * 8);
        private static readonly Rect MatchAction = new(MatchLeft, 276, 269, 44);
        private static readonly Rect ExitAction = new(MatchLeft, 506, 269, 44);
        private static readonly Color Ink = new(.10f, .15f, .16f);
        private static readonly Color Cream = new(.98f, .91f, .78f);
        private static readonly Color Muted = new(.72f, .77f, .73f);
        private static readonly Color Gold = new(.94f, .74f, .40f);
        private static readonly Color LightSquare = new(.91f, .81f, .64f);
        private static readonly Color DarkSquare = new(.42f, .56f, .48f);

        private static readonly DialogueLine[] TournamentWon =
        {
            new("Ксюша", "ШАХ И МААААТ!!! Я выиграла! Я выиграла в турнире!"),
            new("Муми-папа", "Поздравляю, Ксюша! Меня в Муми-Долине еще никому выиграть не удалось! Я обязательно напишу об этом в своих мемуарах и разберу нашу с тобой партию! Ну а тебе присуждается титул Победителя Зимнего Шахматного Турнира!")
        };

        private static readonly string[] RematchChoices = { "Предложить реванш", "Пока нет" };

        [Serializable]
        private sealed class TournamentDialogue
        {
            [SerializeField] private Interactable resident;
            [SerializeField] private string speaker;
            [SerializeField, TextArea] private string[] afterEachWin;

            public void UpdateForWins(int wins)
            {
                int index = wins - 1;
                if (resident != null && afterEachWin != null && index >= 0 && index < afterEachWin.Length)
                    resident.SetDialogueLines(new[] { new DialogueLine(speaker, afterEachWin[index]) });
            }
        }

        private readonly System.Random random = new();
        private readonly List<Move> promotions = new(4);
        private readonly ChessTournament tournament = new();
        private PlayerInteraction player;
        private AudioSource matchMusicSource;
        private int selected = -1;
        private float botMoveAt;
        private GUIStyle textStyle;
        internal bool IsBoardOpen => player != null;

        public override string Prompt => tournament?.Outcome switch
        {
            Result.Won => tournament.Finished ? null : "сыграть следующий матч",
            Result.Lost => "предложить реванш",
            _ => base.Prompt
        };

        public override void Interact(PlayerInteraction actor)
        {
            if (player != null || actor.IsBusy || pieces == null || tournament.Finished)
                return;

            if (tournament.Outcome == Result.Lost)
            {
                var offer = new[] { new DialogueLine(tournament.OpponentName, "Ну что, сыграем ещё раз?") };
                actor.TryShowDialogueWithChoices(offer, RematchChoices, 0, choice =>
                {
                    if (choice == 0 && isActiveAndEnabled && tournament.Retry())
                        OpenBoard(actor);
                });
                return;
            }

            tournament.NextMatch();
            OpenBoard(actor);
        }

        private void OpenBoard(PlayerInteraction actor)
        {
            player = actor;
            player.BeginActivity();
            ResetSelection();
            if (matchMusic != null)
            {
                if (matchMusicSource == null)
                {
                    matchMusicSource = gameObject.AddComponent<AudioSource>();
                    matchMusicSource.playOnAwake = false;
                    matchMusicSource.clip = matchMusic;
                    matchMusicSource.loop = true;
                    matchMusicSource.volume = .32f;
                }
                matchMusicSource.Play();
                if (backgroundMusic != null)
                    backgroundMusic.PauseWhilePlaying(matchMusicSource);
            }
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (player == null)
                return;

            var keyboard = Keyboard.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                Close();
                return;
            }

            if (keyboard != null && keyboard.backslashKey.isPressed &&
                keyboard.rightBracketKey.isPressed && keyboard.leftBracketKey.isPressed &&
                (keyboard.backslashKey.wasPressedThisFrame || keyboard.rightBracketKey.wasPressedThisFrame ||
                 keyboard.leftBracketKey.wasPressedThisFrame) && tournament.SkipWithWin())
            {
                OnMovePlayed();
                return;
            }

            if (!tournament.PlayerTurn && tournament.Outcome == Result.Playing &&
                Time.time >= botMoveAt && tournament.PlayBot(random))
            {
                OnMovePlayed();
                return;
            }

            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                HandleClick();
        }

        private static float PanelScale => Mathf.Min((Screen.width - 20f) / PanelWidth, (Screen.height - 20f) / PanelHeight);

        private static Vector2 PanelOrigin(float scale) =>
            new((Screen.width - PanelWidth * scale) / 2f, (Screen.height - PanelHeight * scale) / 2f);

        private static Vector2 PanelPointer(float scale)
        {
            if (Mouse.current == null || scale <= 0)
                return new Vector2(-1f, -1f);

            Vector2 pointer = Mouse.current.position.ReadValue();
            pointer.y = Screen.height - pointer.y;
            return (pointer - PanelOrigin(scale)) / scale;
        }

        private void HandleClick()
        {
            Vector2 pointer = PanelPointer(PanelScale);
            if (ExitAction.Contains(pointer))
            {
                Close();
                return;
            }
            if (MatchAction.Contains(pointer) && tournament.Retry())
            {
                ResetSelection();
                return;
            }
            if (!tournament.PlayerTurn)
                return;

            if (promotions.Count > 0)
            {
                for (int i = 0; i < promotions.Count; i++)
                    if (PromotionRect(i).Contains(pointer))
                    {
                        Play(promotions[i]);
                        return;
                    }
            }
            else if (BoardArea.Contains(pointer))
            {
                int file = (int)((pointer.x - BoardLeft) / Tile);
                int rank = 7 - (int)((pointer.y - BoardTop) / Tile);
                SelectSquare(rank * 8 + file);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Close();
        }

        private void Close()
        {
            if (matchMusicSource != null)
                matchMusicSource.Stop();
            if (player == null)
                return;

            player.EndActivity();
            player = null;
        }

        private void ResetSelection()
        {
            selected = -1;
            promotions.Clear();
            botMoveAt = Time.time + .4f;
        }

        private void Play(Move move)
        {
            if (tournament.TryPlay(move))
                OnMovePlayed();
        }

        private void OnMovePlayed()
        {
            ResetSelection();
            DialogueLine[] dialogue = tournament.Outcome switch
            {
                Result.Won => tournament.Finished ? TournamentWon : new DialogueLine[]
                {
                    new("Ксюша", "Получилось!"),
                    new(tournament.OpponentName, "Здорово сыграно, Ксюша! Спасибо за партию."),
                    new("Муми-папа", tournament.Wins == 2
                        ? "В финале сыграешь со мной. Подходи к столу, когда будешь готова."
                        : "Когда будешь готова, подходи к столу. Nyota ждёт.")
                },
                Result.Lost => new DialogueLine[]
                {
                    new("Ксюша", "Мат… Я совсем не заметила, что королю некуда идти."),
                    new(tournament.OpponentName, "Хорошая партия, Ксюша. Если захочешь реванша, я буду у стола.")
                },
                _ => null
            };

            if (dialogue == null)
                return;

            if (tournament.Outcome == Result.Won)
            {
                if (residentDialogues != null)
                    foreach (TournamentDialogue resident in residentDialogues)
                        resident.UpdateForWins(tournament.Wins);
                if (tardisVisit != null)
                    tardisVisit.UpdateTournament(tournament.Wins);
            }

            PlayerInteraction actor = player;
            Close();
            if (tournament.Finished && investigation != null)
                investigation.Begin(actor, dialogue);
            else if (tournament.Outcome == Result.Won && tournament.Wins == 1 && tardisVisit != null)
                tardisVisit.Announce(actor, dialogue);
            else if (tournament.Outcome == Result.Won && tournament.Wins == 2 && finale != null)
                finale.Begin(actor, dialogue);
            else
                actor.TryShowDialogue(dialogue);
        }

        private void SelectSquare(int square)
        {
            if (selected >= 0 && selected != square)
            {
                foreach (Move move in tournament.Moves)
                {
                    if (move.FromSquare != selected || move.ToSquare != square)
                        continue;
                    if (move.Promotion == Piece.None)
                    {
                        Play(move);
                        return;
                    }
                    promotions.Add(move);
                }
                if (promotions.Count > 0)
                    return;
            }
            selected = selected != square && tournament.Position[square].IsWhite() ? square : -1;
        }

        private void OnGUI()
        {
            if (player == null || Event.current.type != EventType.Repaint)
                return;

            textStyle ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Clip };
            Matrix4x4 previousMatrix = GUI.matrix;
            int previousDepth = GUI.depth;
            GUI.depth = -10;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(.035f, .07f, .075f, .84f));

            float scale = PanelScale;
            if (scale > 0f)
            {
                Vector2 offset = PanelOrigin(scale);
                GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
                Fill(new Rect(0, 0, PanelWidth, PanelHeight), Ink);
                Fill(new Rect(0, 0, PanelWidth, 3), Gold);
                Label(new Rect(45, 24, 735, 36), "Зимний шахматный турнир", 29, Cream, bold: true);
                Fill(new Rect(45, 69, 810, 1), new Color(.32f, .40f, .38f));
                DrawBoard();
                DrawMatch();
            }

            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void DrawBoard()
        {
            ulong targets = 0;
            if (selected >= 0 && tournament.PlayerTurn && promotions.Count == 0)
            {
                foreach (Move move in tournament.Moves)
                    if (move.FromSquare == selected)
                        targets |= 1UL << move.ToSquare;
            }
            Move? last = tournament.LastMove;
            for (int rank = 0; rank < 8; rank++)
            {
                for (int file = 0; file < 8; file++)
                {
                    int square = rank * 8 + file;
                    bool dark = (rank + file) % 2 == 0;
                    var rect = new Rect(BoardLeft + file * Tile, BoardTop + (7 - rank) * Tile, Tile, Tile);
                    Piece piece = tournament.Position[square];
                    bool lastMove = last.HasValue && (last.Value.FromSquare == square || last.Value.ToSquare == square);
                    bool option = (targets & (1UL << square)) != 0;
                    Color background = dark ? DarkSquare : LightSquare;
                    if (lastMove)
                        background = Color.Lerp(background, Gold, .55f);
                    if (option && piece != Piece.None)
                        background = Color.Lerp(background, Gold, .7f);
                    if (square == selected)
                        background = Gold;
                    if (tournament.InCheck && (piece & Piece.TypeMask) == Piece.King &&
                        piece.Color() == tournament.Position.SideToMove)
                        background = new Color(.77f, .38f, .31f);
                    Fill(rect, background);
                    DrawPiece(rect, piece);
                    if (option && piece == Piece.None)
                        Fill(new Rect(rect.center.x - 5, rect.center.y - 5, 10, 10), new Color(.13f, .30f, .24f, .65f));
                    if (file == 0)
                        Label(new Rect(rect.x + 3, rect.y + 1, 16, 17), (rank + 1).ToString(), 12, Ink);
                    if (rank == 0)
                        Label(new Rect(rect.xMax - 13, rect.yMax - 17, 13, 17), ((char)('a' + file)).ToString(), 12, Ink);
                }
            }
        }

        private void DrawMatch()
        {
            const float left = 554f;
            const float width = 301f;
            Fill(new Rect(left, 90, width, 480), new Color(.14f, .20f, .20f));
            Label(new Rect(left + 16, 106, width - 32, 29),
                $"Матч {tournament.Match + 1} из {ChessTournament.MatchCount}", 20, Cream, bold: true);
            Label(new Rect(left + 16, 140, width - 32, 28), tournament.OpponentName, 21, Gold);

            string status = tournament.Outcome switch
            {
                Result.Stalemate => "Ничья · пат",
                Result.Repetition => "Ничья · повторение позиции",
                Result.FiftyMove => "Ничья · правило 50 ходов",
                Result.InsufficientMaterial => "Ничья · недостаточно фигур",
                _ => tournament.PlayerTurn ? (tournament.InCheck ? "Вам шах" : "Ваш ход") : "Ход бота"
            };
            Fill(new Rect(left + 16, 184, width - 32, 1), new Color(.32f, .40f, .38f));
            Label(new Rect(left + 16, 204, width - 32, 38), status, 20, Cream, bold: true);

            if (promotions.Count > 0)
                DrawPromotion();
            else if (tournament.Outcome == Result.Playing)
            {
                Label(new Rect(left + 16, 249, width - 32, 28), $"Вы играете белыми · ход {tournament.MoveNumber}", 16, Muted);
                if (tournament.LastMove is Move last)
                    Label(new Rect(left + 16, 281, width - 32, 28), $"Последний ход  {last}", 16, Muted);
            }
            else
            {
                DrawButton(MatchAction, "Перезапустить матч", primary: true);
            }

            DrawButton(ExitAction, "Выйти  ·  Esc");
        }

        private static Rect PromotionRect(int index) => new(MatchLeft + index * 68f, 282, 62, 62);

        private void DrawPromotion()
        {
            Label(new Rect(MatchLeft, 249, 269, 27), "Превратить пешку в", 17, Muted);
            Vector2 pointer = PanelPointer(PanelScale);
            for (int i = 0; i < promotions.Count; i++)
            {
                Rect rect = PromotionRect(i);
                Fill(rect, rect.Contains(pointer) ? Gold : LightSquare);
                DrawPiece(rect, promotions[i].Promotion);
            }
        }

        private void DrawPiece(Rect square, Piece piece)
        {
            if (piece == Piece.None)
                return;

            var target = new Rect(square.x + 2, square.y + 2, square.width - 4, square.height - 4);
            var uv = new Rect((Pieces.Order(piece) - 1) / 6f, piece.IsBlack() ? .5f : 0f, 1f / 6f, .5f);
            GUI.DrawTextureWithTexCoords(target, pieces, uv, true);
        }

        private void DrawButton(Rect rect, string text, bool primary = false)
        {
            bool hover = rect.Contains(PanelPointer(PanelScale));
            Color background = primary ? Gold : new Color(.23f, .31f, .30f);
            Fill(rect, hover ? Color.Lerp(background, Cream, .20f) : background);
            Label(rect, text, 17, primary ? Ink : Cream, bold: true, center: true);
        }

        private void Label(Rect rect, string text, int size, Color color, bool bold = false, bool center = false)
        {
            textStyle.fontSize = size;
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            textStyle.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            textStyle.normal.textColor = color;
            GUI.Label(rect, text, textStyle);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
