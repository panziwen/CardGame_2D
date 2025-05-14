using UnityEngine;

public class TableSystem : BaseSystem
{
    private readonly AllGameUseDataSet _allGameUseDataSet;
    private readonly EventCenter       _eventCenter;
    private          TableView         _table;

    public TableSystem(AllGameUseDataSet allGameUseDataSet, EventCenter eventCenter)
    {
        _allGameUseDataSet = allGameUseDataSet;
        _eventCenter       = eventCenter;
    }

    public void CreateTable()
    {
        _table = GameObject.Instantiate(_allGameUseDataSet.Table, Vector3.zero, Quaternion.identity);
        if (_table != null)
        {
            _table.Init(this, () =>
            {
                _table.Show();
                _eventCenter.TableInit.Invoke();
            });
        }
    }
}