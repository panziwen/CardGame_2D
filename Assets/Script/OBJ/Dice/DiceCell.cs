using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiceCell : OBJ
{
    public DicePackage    DicePackage = new DicePackage();
    public SpriteRenderer SpriteRenderer;
    public Image          valueBG;
    public TMP_Text       value;


    protected override void FirstInit()
    {
        if (SpriteRenderer == null)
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