namespace ChessUniverse.Library.Progress;

// Ինչպես է խնդիրը լուծվել։
public enum SolveGrade
{
    Assisted,    // օգնությամբ. զինվորը մնում է տեղում
    Good,        // սխալներով, բայց առանց օգնության. +1 քայլ
    Brilliant,   // առաջին փորձից, առանց սխալի. +1 քայլ (մեկնարկից՝ կրկնակի քայլ)
}
