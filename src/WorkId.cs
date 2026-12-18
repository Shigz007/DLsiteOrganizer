namespace Organizer;

static class WorkId {
    // Only known work prefixes, not maker IDs (RG, VG, BG).
    // Keep leading zeroes, and preserve the previous 6–9 digit range.
    internal const string Pattern=@"(?:RJ|VJ|BJ|RE|RT)[0-9]{6,9}";
    const RegexOptions Options=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    static readonly Regex Exact=new(@"\A"+Pattern+@"\z",Options);
    static readonly Regex InFilename=new(@"(?<![a-zA-Z0-9])"+Pattern+@"(?![0-9])",Options);
    public static bool IsValid(string id)=>Exact.IsMatch(id);
    public static string FromFilename(string file){
        var ids=InFilename.Matches(Path.GetFileName(file)).Select(m=>m.Value.ToUpperInvariant()).Distinct().ToArray();
        if(ids.Length!=1)throw new IOException(ids.Length==0?"未找到作品编号":"存在多个作品编号");
        return ids[0];
    }
    public static string[] Storefronts(string id)=>id[..2] switch{
        "RJ" or "RE"=>["maniax"],
        "VJ"=>["pro","soft"],
        "BJ"=>["books","comic","girls-pro"],
        _=>[]
    };
}
