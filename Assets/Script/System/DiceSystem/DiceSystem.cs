using UnityEngine;

public class DiceSystem : BaseSystem
{
    public DiceCell GetDice()
    {
        var dice = GameObject.Instantiate(GM.AllGameUseDataSet.Dice, Vector3.zero, Quaternion.identity);
        dice.DiceInit();
        return dice;
    }
}