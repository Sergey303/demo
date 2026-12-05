namespace Simulation.OpenGL;

// Five columns per glyph, low bit at the top.
internal sealed class PixelText(int width, int height)
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .:-/+@=!*?_";
    private static readonly byte[] Columns = Convert.FromHexString(
        "7E1111117E7F494949363E414141227F4141221C7F494949417F090909013E4149497A7F0808087F00417F41002040413F017F081422417F404040407F020C027F7F0408107F3E4141413E7F090909063E4151215E7F09192946464949493101017F01013F4040403F1F2040201F3F4038403F631408146307087008076151494543" +
        "3E5149453E00427F4000426151494641494949361814127F1027494949313E4949493201710905033649494936264949493E" +
        "0000000000006060000000363600000808080808201008040208083E08083E415D554E141414141400005F000014083E081402015109064040404040");

    private readonly List<float> vertices = [];

    public void Line(string value, int x, int y, int scale, float bright = 1)
    {
        foreach (char character in value.ToUpperInvariant())
        {
            if (x + 5 * scale >= width) break;
            int glyph = Alphabet.IndexOf(character);
            if (glyph < 0) glyph = Alphabet.Length - 1;
            for (int column = 0; column < 5; column++)
                for (int row = 0; row < 7; row++)
                    if ((Columns[glyph * 5 + column] & (1 << row)) != 0)
                        Quad(x + column * scale, y + row * scale, scale, scale, bright);
            x += 6 * scale;
        }
    }

    public void Quad(int x, int y, int w, int h, float shade)
    {
        float l = 2f * x / width - 1, r = 2f * (x + w) / width - 1;
        float t = 1 - 2f * y / height, b = 1 - 2f * (y + h) / height;
        vertices.AddRange([l,t,0,shade, r,t,0,shade, r,b,0,shade, l,t,0,shade, r,b,0,shade, l,b,0,shade]);
    }

    public float[] Build() => vertices.ToArray();
}
