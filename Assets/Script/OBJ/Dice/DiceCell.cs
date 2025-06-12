using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiceCell : OBJ
{
    public DicePackage    DicePackage;
    public SpriteRenderer SpriteRenderer;
    public Image          valueBG;
    public TMP_Text       value;

    public void Init(DicePackage package)
    {
        DicePackage = package;
        gameObject.SetActive(false);
    }

    protected override void FirstInit()
    {
        if (!SpriteRenderer)
        {
            SpriteRenderer.GetComponent<SpriteRenderer>();
        }
    }

    private void Refresh()
    {
        var data = DicePackage.GetValue();
        if (data != null)
        {
            value.text = data.FaceValue.ToString();
        }
        else
        {
            value.text = 0.ToString();
        }
    }
}