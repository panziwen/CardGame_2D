public class TableView : OBJ
{
    public  CardParent       playerCardBoxParent;
    public  CardParent       publicCardBoxParent;
    public  CardParent       npcCardBoxParent;
    public  CharacterPackage Player => playerCardBoxParent.Self;
    public  CharacterPackage Npc    => npcCardBoxParent.Self;
    public  bool             isShow = false;
    private TableSystem      _tableSystem;

    public void Init(TableSystem tableSystem)
    {
        _tableSystem = tableSystem;
        HideAll();
        Hide();
    }

    public void SetCard(BelongTo __belongTo, CardCell __cell)
    {
        switch (__belongTo)
        {
            case BelongTo.Player:
                playerCardBoxParent.SetCell(__cell);
                break;
            case BelongTo.Npc:
                npcCardBoxParent.SetCell(__cell);
                break;
            case BelongTo.Public:
                publicCardBoxParent.SetCell(__cell);
                break;
            default:
                $"{nameof(BelongTo)}:{__belongTo}超限".Exception();
                break;
        }
    }

    public void HideAll()
    {
        playerCardBoxParent.CloseAll();
        npcCardBoxParent.CloseAll();
        publicCardBoxParent.CloseAll();
    }

    public void DestroyAllCard()
    {
        playerCardBoxParent.DestroyAllCard();
        npcCardBoxParent.DestroyAllCard();
        publicCardBoxParent.DestroyAllCard();
    }

    public void ShowAll()
    {
        playerCardBoxParent.ShowAll();
        npcCardBoxParent.ShowAll();
        publicCardBoxParent.ShowAll();
    }

    public void Hide()
    {
        isShow = false;
        gameObject.SetActive(false);
    }

    public void Show()
    {
        isShow = true;
        gameObject.SetActive(true);

        // switch (__belongTo)
        // {
        //     case BelongTo.Player:
        //         playerCardBoxParent.Show(i);
        //         break;
        //     case BelongTo.Npc:
        //         npcCardBoxParent.Show(i);
        //         break;
        //     case BelongTo.Public:
        //         publicCardBoxParent.Show(i);
        //         break;
        //     default:
        //         $"{nameof(BelongTo)}:{__belongTo}超限".Exception();
        //         break;
        // }
    }
}