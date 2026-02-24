using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class RuleDisplayPanel : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RuleCardUI ruleCardPrefab;
    [SerializeField] private Transform cardContainer;
    [SerializeField] private float autoHideTime = 3f;

    private List<RuleCardUI> _spawnedCards = new List<RuleCardUI>();

    private void OnEnable()
    {
        if (DataStream.I != null && DataStream.I.EventCenter != null)
        {
            DataStream.I.EventCenter.RulesChanged.RemoveListener(OnRulesChanged);
            DataStream.I.EventCenter.RulesChanged.AddListener(OnRulesChanged);
        }
        
        // 第一次打开如果已经有规则则刷新
        if (RuleModifierManager.I != null && RuleModifierManager.I.ActiveRules.Count > 0)
        {
            RefreshUI();
        }
    }

    private void OnDisable()
    {
        if (DataStream.I != null && DataStream.I.EventCenter != null)
        {
            DataStream.I.EventCenter.RulesChanged.RemoveListener(OnRulesChanged);
        }
    }

    private void OnRulesChanged()
    {
        RefreshUI();
        if (_spawnedCards.Count > 0)
        {
            ShowPanel(true);
            StopAllCoroutines();
            StartCoroutine(AutoHideRoutine());
        }
    }

    public void RefreshUI()
    {
        if (RuleModifierManager.I == null) return;

        foreach (var card in _spawnedCards)
        {
            if (card != null) Destroy(card.gameObject);
        }
        _spawnedCards.Clear();

        var rules = RuleModifierManager.I.ActiveRules;
        foreach (var rule in rules)
        {
            var card = Instantiate(ruleCardPrefab, cardContainer);
            card.SetData(rule);
            _spawnedCards.Add(card);
        }
    }

    public void ShowPanel(bool show)
    {
        if (panelRoot) panelRoot.SetActive(show);
    }

    private IEnumerator AutoHideRoutine()
    {
        yield return new WaitForSeconds(autoHideTime);
        ShowPanel(false);
    }
}
