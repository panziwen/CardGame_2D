using System;

[Serializable]
public class CusValue
{
    private float value;
    private int   valueInt => (int)value;

    public float Value
    {
        get => value;
        set => SetValue(value);
    }

    public int ValueInt => valueInt;

    public Action      OnValueChanged;
    public Action<int> OnValueChangedHasValue;

    public CusValue()
    {
        value = 0;
    }

    public CusValue(float value)
    {
        this.value = value;
    }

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
