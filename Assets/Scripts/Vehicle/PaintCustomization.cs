using UnityEngine;

namespace RealDrive
{
    /// <summary>Persistent paint shop for the generated player vehicle body panels.</summary>
    public sealed class PaintCustomization : MonoBehaviour
    {
        const string UnlockedKey = "RD_Paint_Unlocked";
        const string SelectedKey = "RD_Paint_Selected";
        static readonly Color[] Paints =
        {
            new Color(.025f, .22f, .82f), new Color(.82f, .035f, .025f),
            new Color(.92f, .92f, .88f), new Color(.035f, .045f, .06f),
            new Color(.02f, .62f, .48f), new Color(.78f, .32f, .025f),
            new Color(.42f, .08f, .68f), new Color(.08f, .68f, .88f)
        };
        static readonly string[] PaintNames =
        {
            "RACING BLUE", "RACE RED", "PEARL WHITE", "MIDNIGHT BLACK",
            "EMERALD", "SUNSET ORANGE", "ROYAL PURPLE", "ELECTRIC CYAN"
        };
        static readonly int ColorId = Shader.PropertyToID("_Color");
        Renderer[] bodyPanels;
        MaterialPropertyBlock block;
        public int SelectedIndex => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, Mathf.Max(0, UnlockedCount - 1));
        public int UnlockedCount => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, Paints.Length);
        public string CurrentPaintName => PaintNames[SelectedIndex];
        public int NextPaintCost => 250 + (UnlockedCount - 1) * 150;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            System.Collections.Generic.List<Renderer> panels = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].gameObject.name;
                if (n == "Sculpted Lower Body" || n == "Hood" || n == "Rear Wing") panels.Add(all[i]);
            }
            bodyPanels = panels.ToArray();
            ApplySelectedPaint();
        }

        public void SelectNext()
        {
            PlayerPrefs.SetInt(SelectedKey, (SelectedIndex + 1) % UnlockedCount);
            PlayerPrefs.Save(); ApplySelectedPaint();
        }
        public void SelectPrevious()
        {
            PlayerPrefs.SetInt(SelectedKey, (SelectedIndex - 1 + UnlockedCount) % UnlockedCount);
            PlayerPrefs.Save(); ApplySelectedPaint();
        }
        public bool BuyNextPaint()
        {
            if (UnlockedCount >= Paints.Length || !CareerProgression.TrySpendCredits(NextPaintCost)) return false;
            int unlocked = UnlockedCount + 1;
            PlayerPrefs.SetInt(UnlockedKey, unlocked);
            PlayerPrefs.SetInt(SelectedKey, unlocked - 1);
            PlayerPrefs.Save(); ApplySelectedPaint(); return true;
        }
        public void ApplySelectedPaint()
        {
            if (bodyPanels == null || block == null) return;
            Color color = Paints[SelectedIndex];
            for (int i = 0; i < bodyPanels.Length; i++)
            {
                if (bodyPanels[i] == null) continue;
                bodyPanels[i].GetPropertyBlock(block);
                block.SetColor(ColorId, color);
                bodyPanels[i].SetPropertyBlock(block);
            }
        }
    }
}
