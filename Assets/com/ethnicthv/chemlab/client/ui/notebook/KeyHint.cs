namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A key, and what it does right now.
    /// </summary>
    public readonly struct KeyHint
    {
        public string Key { get; }
        public string Action { get; }

        public KeyHint(string key, string action)
        {
            Key = key;
            Action = action;
        }
    }
}
