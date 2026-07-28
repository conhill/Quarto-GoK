using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Piece : MonoBehaviour
{
    // Start is called before the first frame update

    public bool isWhite;
    public bool isKing;
    public bool isSquare;
    public bool isSolid;

    public bool isTall;
    public int x;
    public int y;

    //checkers rule on force jumping
    public bool ValidMove(Piece[,] board, int x1, int y1, int x2, int y2)
    {
        //if you are on top of another piece

        if (board[x2, y2] != null)
        {
            return false;
        }
        return true;
    }

    public int GetPieceId()
    {
        switch (name.Replace("(Clone)", "").Trim())
        {
            case "quarto_white_tall_square_solid": return 0;
            case "quarto_white_short_square_solid": return 1;
            case "quarto_white_tall_circle_solid": return 2;
            case "quarto_white_short_circle_solid": return 3;
            case "quarto_white_tall_square_hollow": return 4;
            case "quarto_white_short_square_hollow": return 5;
            case "quarto_white_tall_circle_hollow": return 6;
            case "quarto_white_short_circle_hollow": return 7;
            case "quarto_black_tall_square_solid": return 8;
            case "quarto_black_short_square_solid": return 9;
            case "quarto_black_tall_circle_solid": return 10;
            case "quarto_black_short_circle_solid": return 11;
            case "quarto_black_tall_square_hollow": return 12;
            case "quarto_black_short_square_hollow": return 13;
            case "quarto_black_tall_circle_hollow": return 14;
            case "quarto_black_short_circle_hollow": return 15;
            default: return -1;
        }
    }

    public string GetCharacteristics()
    {
        string color = isWhite ? "White" : "Black";
        string height = isTall ? "Tall" : "Short";
        string shape = isSquare ? "Square" : "Circle";
        string fill = isSolid ? "Solid" : "Hollow";

        return string.Format("{0} · {1} · {2} · {3}", color, height, shape, fill);
    }
}
