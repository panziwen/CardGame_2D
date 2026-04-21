using System;

[Serializable]
public class CusValue
{
    public  Action      OnValueChanged;
    public  Action<int> OnValueChangedHasValue;
    private float       value;

    public CusValue()
    {
        value = 0;
    }

    public CusValue(float value)
    {
        this.value = value;
    }

    private int valueInt => (int)value;

    public float Value
    {
        get => value;
        set => SetValue(value);
    }

    public int ValueInt => valueInt;

    public static CusValue operator ++(CusValue _value)
    {
        _value.value++;
        _value.OnValueChanged?.Invoke();
        _value.OnValueChangedHasValue?.Invoke(_value.valueInt);
        return _value;
    }

    public static CusValue operator --(CusValue _value)
    {
        _value.value--;
        _value.OnValueChanged?.Invoke();
        _value.OnValueChangedHasValue?.Invoke(_value.valueInt);
        return _value;
    }

    private void SetValue(float value)
    {
        this.value = value;
        OnValueChanged?.Invoke();
        OnValueChangedHasValue?.Invoke(valueInt);
    }
}
