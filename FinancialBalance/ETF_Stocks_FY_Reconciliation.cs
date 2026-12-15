using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Data.OleDb;
using System.Globalization;

namespace FinancialBalance
{
    public partial class ETF_Stocks_FY_Reconciliation : Form
    {
        bool Filling;

        //The Portfolio dropdown shows descriptions but filters on codes, so the codes are kept
        //in a list running parallel to the items - two portfolios sharing a description still
        //filter correctly.  A null entry is the "All" row.
        List<string> PortfolioCodes = new List<string>();

        public ETF_Stocks_FY_Reconciliation()
        {
            InitializeComponent();
        }

        private void ETF_Stocks_FY_Reconciliation_Load(object sender, EventArgs e)
        {
            Filling = true;
            Fill_Financial_Year();
            Fill_Portfolio();
            Fill_Entry_Lists();
            Filling = false;

            Clear_Grid();
            Get_Data();

            //the dropdowns were filled with events suppressed, so the description and the
            //defaults are resolved once here for whatever they landed on
            Show_Entry_Description();
            Apply_Defaults();
        }

        private void MnPropertySale_Click(object sender, EventArgs e)
        {
            Property_Sale Property_Sale = new Property_Sale();
            Property_Sale.Show();
            this.Close();
        }

        private void MnPropertyPurchase_Click(object sender, EventArgs e)
        {
            Property_Purchase Property_Purchase = new Property_Purchase();
            Property_Purchase.Show();
            this.Close();
        }

        private void MnPropertyRentalIncome_Click(object sender, EventArgs e)
        {
            Property_Rental_Income Property_Rental_Income = new Property_Rental_Income();
            Property_Rental_Income.Show();
            this.Close();
        }

        private void MnPropertyRentalBankExpense_Click(object sender, EventArgs e)
        {
            Property_Rental_Bank_Expense Property_Rental_Bank_Expense = new Property_Rental_Bank_Expense();
            Property_Rental_Bank_Expense.Show();
            this.Close();
        }

        private void MnPropertyRentalExpense_Click(object sender, EventArgs e)
        {
            Property_Rental_Expense Property_Rental_Expense = new Property_Rental_Expense();
            Property_Rental_Expense.Show();
            this.Close();
        }

        private void MnPropertySetup_Click(object sender, EventArgs e)
        {
            Setup_Property Setup_Property = new Setup_Property();
            Setup_Property.Show();
            this.Close();
        }

        private void MnSuperProcess_Click(object sender, EventArgs e)
        {
            Super_Financial_Year Super_Financial_Year = new Super_Financial_Year();
            Super_Financial_Year.Show();
            this.Close();
        }

        private void MnDaily_Click(object sender, EventArgs e)
        {
            Daily_Input Daily_Input = new Daily_Input();
            Daily_Input.Show();
            this.Close();
        }

        private void MnMonthlyClosing_Click(object sender, EventArgs e)
        {
            Monthly_Closing Monthly_Closing = new Monthly_Closing();
            Monthly_Closing.Show();
            this.Close();
        }

        private void MnETFStocksCostBase_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Cost_Base_Adjustment ETF_Stocks_Cost_Base_Adjustment = new ETF_Stocks_Cost_Base_Adjustment();
            ETF_Stocks_Cost_Base_Adjustment.Show();
            this.Close();
        }

        private void MnETFStocksTaxInterest_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Tax_Interest ETF_Stocks_Tax_Interest = new ETF_Stocks_Tax_Interest();
            ETF_Stocks_Tax_Interest.Show();
            this.Close();
        }

        private void MnETFStocksPrice_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Price ETF_Stocks_Price = new ETF_Stocks_Price();
            ETF_Stocks_Price.Show();
            this.Close();
        }

        private void MnETFStocksInvestment_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Investment ETF_Stocks_Investment = new ETF_Stocks_Investment();
            ETF_Stocks_Investment.Show();
            this.Close();
        }

        private void MnETFStocksPurchase_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Purchase ETF_Stocks_Purchase = new ETF_Stocks_Purchase();
            ETF_Stocks_Purchase.Show();
            this.Close();
        }

        private void MnETFStocksSale_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Sale ETF_Stocks_Sale = new ETF_Stocks_Sale();
            ETF_Stocks_Sale.Show();
            this.Close();
        }

        private void MnETFStocksDistribution_Click(object sender, EventArgs e)
        {
            ETF_Stocks_Distribution ETF_Stocks_Distribution = new ETF_Stocks_Distribution();
            ETF_Stocks_Distribution.Show();
            this.Close();
        }

        //---- the filters ---------------------------------------------------------

        //Most recently closed year first, the one usually being reconciled
        private void Fill_Financial_Year()
        {
            CmbFinYear.Items.Clear();

            Mdl1.Ssql = "select [Name] from TblFinancialYear order by [End_Date] Desc";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                CmbFinYear.Items.Add(reader["Name"].ToString().Trim());
            }
            reader.Close();

            if (CmbFinYear.Items.Count > 0)
            {
                CmbFinYear.SelectedIndex = 0;
            }
        }

        //Main Only narrows the list itself, so a non-main portfolio cannot be chosen while it
        //is ticked - otherwise the page would show an empty table with no explanation.
        private void Fill_Portfolio()
        {
            CmbPortfolio.Items.Clear();
            PortfolioCodes.Clear();

            CmbPortfolio.Items.Add("All");
            PortfolioCodes.Add(null);

            Mdl1.Ssql = "select Portfolio_Code, [Description] from TblETFStocksPortfolioCode"
                      + (chkMainOnly.Checked ? " where [Is_Main] = True" : "")
                      + " order by Portfolio_Code";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string TmpCode = reader["Portfolio_Code"].ToString().Trim();
                string TmpDesc = reader["Description"].ToString().Trim();
                if (TmpDesc == "")
                {
                    TmpDesc = TmpCode;
                }
                CmbPortfolio.Items.Add(TmpDesc);
                PortfolioCodes.Add(TmpCode);
            }
            reader.Close();

            CmbPortfolio.Text = "All";
        }

        private void CmbFinYear_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            Get_Data();
        }

        private void CmbPortfolio_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            Get_Data();
        }

        private void chkMainOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            //the portfolio list itself changes, so rebuild it from the top
            Filling = true;
            Fill_Portfolio();
            Filling = false;
            Get_Data();
        }

        private string Selected_Portfolio_Code()
        {
            int idx = CmbPortfolio.SelectedIndex;
            if (idx < 0 || idx >= PortfolioCodes.Count)
            {
                return null;
            }
            return PortfolioCodes[idx];
        }

        private string Portfolio_Filter()
        {
            string TmpCode = Selected_Portfolio_Code();
            if (TmpCode != null)
            {
                return " and [Portfolio_Code] = '" + TmpCode + "'";
            }
            //"All" still respects Main Only, and a row carrying no code at all belongs to no
            //main portfolio, so it drops out with the rest.
            if (chkMainOnly.Checked)
            {
                return " and [Portfolio_Code] In (select Portfolio_Code from TblETFStocksPortfolioCode where [Is_Main] = True)";
            }
            return "";
        }

        //---- formatting ----------------------------------------------------------

        //AUD and USD are shown with a dollar sign; any other currency stays bare.
        //A negative reads -$12.34 rather than $-12.34.
        private bool Is_Dollar(string parCurr)
        {
            if (parCurr == null)
            {
                return false;
            }
            string TmpCurr = parCurr.Trim().ToUpper();
            return (TmpCurr == "AUD" || TmpCurr == "USD");
        }

        private string Money(double parValue, string parCurr)
        {
            if (!Is_Dollar(parCurr))
            {
                return Mdl1.FormatAmt(parValue);
            }
            if (parValue < 0)
            {
                return "-$" + Mdl1.FormatAmt(Math.Abs(parValue));
            }
            return "$" + Mdl1.FormatAmt(parValue);
        }

        private string Percent(double parValue)
        {
            return parValue.ToString("#,##0.00") + " %";
        }

        private double Read_Double(object parValue)
        {
            double TmpValue;
            if (parValue == null || parValue == DBNull.Value)
            {
                return 0;
            }
            if (double.TryParse(parValue.ToString(), out TmpValue))
            {
                return TmpValue;
            }
            return 0;
        }

        private string Read_Text(object parValue)
        {
            if (parValue == null || parValue == DBNull.Value)
            {
                return "";
            }
            return parValue.ToString().Trim();
        }

        //The stored figure in the plain form the entry boxes use, so loading a row back does
        //not round-trip through the display formatting
        private string Stored(object parValue)
        {
            return Math.Round(Read_Double(parValue), 2).ToString("0.00", CultureInfo.InvariantCulture);
        }

        //Losses in red, gains in green; zero is left alone
        private void Colour_Cell(DataGridViewCell parCell, double parValue)
        {
            if (parValue < 0)
            {
                parCell.Style.ForeColor = System.Drawing.Color.Red;
                parCell.Style.SelectionForeColor = System.Drawing.Color.Red;
            }
            else if (parValue > 0)
            {
                parCell.Style.ForeColor = System.Drawing.Color.Green;
                parCell.Style.SelectionForeColor = System.Drawing.Color.Green;
            }
        }

        //---- the table -----------------------------------------------------------

        private void Clear_Grid()
        {
            gvRecon.Rows.Clear();
            gvRecon.Columns.Clear();

            string[] names = new string[] {
                "Financial Year", "Portfolio Code", "Currency",
                "Previous Investment", "Ending Investment", "On Paper Ending Value",
                "Unrealised Profit/Loss", "Percentage Unrealised Profit/Loss",
                "Distribution/Dividend", "Distribution/Dividend Yield",
                "Distribution/Dividend Reinvested", "Distribution/Dividend Not Reinvested",
                "Capital Gains", "Real Capital Gains",
                "Realised Profit/Loss", "Percentage Realised Profit/Loss" };
            int[] weights = new int[] { 8, 7, 5, 9, 9, 10, 10, 11, 9, 10, 11, 12, 10, 9, 9, 10 };

            gvRecon.ColumnCount = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                gvRecon.Columns[i].Name = names[i];
                gvRecon.Columns[i].FillWeight = weights[i];
                DataGridViewContentAlignment TmpAlign;
                if (i == 0)
                {
                    TmpAlign = DataGridViewContentAlignment.MiddleLeft;
                }
                else if (i <= 2)
                {
                    TmpAlign = DataGridViewContentAlignment.MiddleCenter;
                }
                else
                {
                    TmpAlign = DataGridViewContentAlignment.MiddleRight;
                }
                gvRecon.Columns[i].HeaderCell.Style.Alignment = TmpAlign;
                gvRecon.Columns[i].DefaultCellStyle.Alignment = TmpAlign;
            }
        }

        private void Get_Data()
        {
            try
            {
                Filling = true;
                gvRecon.Rows.Clear();

                string TmpYear = CmbFinYear.Text.Trim();
                if (TmpYear != "")
                {
                    Mdl1.Ssql = "select [Financial_Year], [Portfolio_Code], [Currency], [Previous_Investment],"
                              + " [Investment], [Sold_Amount],"
                              + " [Ending_Investment], [On_Paper_Ending_Value], [Unrealised_Profit_Or_Loss],"
                              + " [Percentage_Unrealised_Profit_Or_Loss], [Total_DistributionDividend],"
                              + " [Total_DistributionDividend_Yield], [Total_DistributionDividend_Reinvested],"
                              + " [Total_DistributionDividend_Not_Reinvested], [Capital_Gains],"
                              + " [Real_Capital_Gains], [Investment_Loan_Interest], [Tax],"
                              + " [Realised_Profit_Or_Loss], [Percentage_Realised_Profit_Or_Loss]"
                              + " from TblETFStocksFinancialYear"
                              + " where [Financial_Year] = '" + TmpYear + "'"
                              + Portfolio_Filter()
                              + " order by [Portfolio_Code]";
                    OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                    OleDbDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        string TmpCode = Read_Text(reader["Portfolio_Code"]);
                        //the row now carries its own currency, so nothing has to be inferred
                        string TmpCurr = Read_Text(reader["Currency"]);

                        double TmpOnPaperPL = Read_Double(reader["Unrealised_Profit_Or_Loss"]);
                        double TmpOnPaperPct = Read_Double(reader["Percentage_Unrealised_Profit_Or_Loss"]);
                        double TmpCapGainPaper = Read_Double(reader["Capital_Gains"]);
                        double TmpCapGainReal = Read_Double(reader["Real_Capital_Gains"]);
                        double TmpRealPL = Read_Double(reader["Realised_Profit_Or_Loss"]);
                        double TmpRealPct = Read_Double(reader["Percentage_Realised_Profit_Or_Loss"]);

                        gvRecon.Rows.Add(new string[] {
                            Read_Text(reader["Financial_Year"]),
                            TmpCode,
                            (TmpCurr == "" ? "-" : TmpCurr),
                            Money(Read_Double(reader["Previous_Investment"]), TmpCurr),
                            Money(Read_Double(reader["Ending_Investment"]), TmpCurr),
                            Money(Read_Double(reader["On_Paper_Ending_Value"]), TmpCurr),
                            Money(TmpOnPaperPL, TmpCurr),
                            Percent(TmpOnPaperPct),
                            Money(Read_Double(reader["Total_DistributionDividend"]), TmpCurr),
                            Percent(Read_Double(reader["Total_DistributionDividend_Yield"])),
                            Money(Read_Double(reader["Total_DistributionDividend_Reinvested"]), TmpCurr),
                            Money(Read_Double(reader["Total_DistributionDividend_Not_Reinvested"]), TmpCurr),
                            Money(TmpCapGainPaper, TmpCurr),
                            Money(TmpCapGainReal, TmpCurr),
                            Money(TmpRealPL, TmpCurr),
                            Percent(TmpRealPct) });

                        DataGridViewRow Row = gvRecon.Rows[gvRecon.Rows.Count - 1];
                        Row.Tag = new string[] {
                            Read_Text(reader["Financial_Year"]), TmpCode, TmpCurr,
                            Stored(reader["Previous_Investment"]), Stored(reader["Investment"]),
                            Stored(reader["Sold_Amount"]), Stored(reader["Ending_Investment"]),
                            Stored(reader["On_Paper_Ending_Value"]), Stored(reader["Unrealised_Profit_Or_Loss"]),
                            Stored(reader["Percentage_Unrealised_Profit_Or_Loss"]),
                            Stored(reader["Total_DistributionDividend"]),
                            Stored(reader["Total_DistributionDividend_Yield"]),
                            Stored(reader["Total_DistributionDividend_Reinvested"]),
                            Stored(reader["Total_DistributionDividend_Not_Reinvested"]),
                            Stored(reader["Capital_Gains"]), Stored(reader["Real_Capital_Gains"]),
                            Stored(reader["Investment_Loan_Interest"]), Stored(reader["Tax"]),
                            Stored(reader["Realised_Profit_Or_Loss"]), Stored(reader["Percentage_Realised_Profit_Or_Loss"]) };
                        Colour_Cell(Row.Cells[6], TmpOnPaperPL);
                        Colour_Cell(Row.Cells[7], TmpOnPaperPct);
                        Colour_Cell(Row.Cells[12], TmpCapGainPaper);
                        Colour_Cell(Row.Cells[13], TmpCapGainReal);
                        Colour_Cell(Row.Cells[14], TmpRealPL);
                        Colour_Cell(Row.Cells[15], TmpRealPct);
                    }
                    reader.Close();
                }

                gvRecon.ClearSelection();
                Filling = false;

                Show_Note();
            }
            catch (Exception ex)
            {
                Filling = false;
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        //Says what is narrowing the table, so an empty one is explainable
        private void Show_Note()
        {
            string TmpText = gvRecon.Rows.Count.ToString() + " row(s)";
            if (CmbFinYear.Items.Count == 0)
            {
                TmpText = "No financial year has been set up yet - see Financial Year Setup.";
            }
            else if (chkMainOnly.Checked)
            {
                TmpText = TmpText + "   -   main portfolios only";
            }
            LblNote.Text = TmpText + Rate_Note();
        }

        //---- the entry section ---------------------------------------------------

        //Guards the recalculation chain while values are being loaded or defaulted, so a
        //stored row is not immediately overwritten by figures worked out from scratch.
        bool Calculating;

        private void Fill_Entry_Lists()
        {
            CmbEntryFinYear.Items.Clear();
            Mdl1.Ssql = "select [Name] from TblFinancialYear order by [End_Date] Desc";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                CmbEntryFinYear.Items.Add(reader["Name"].ToString().Trim());
            }
            reader.Close();

            CmbEntryCode.Items.Clear();
            Mdl1.Ssql = "select Portfolio_Code from TblETFStocksPortfolioCode order by Portfolio_Code";
            cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                CmbEntryCode.Items.Add(reader["Portfolio_Code"].ToString().Trim());
            }
            reader.Close();

            CmbEntryCurrency.Items.Clear();
            Mdl1.Ssql = "select Curr_Code from TblCurrCode order by Curr_Code";
            cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                CmbEntryCurrency.Items.Add(reader["Curr_Code"].ToString().Trim());
            }
            reader.Close();

            if (CmbEntryFinYear.Items.Count > 0) { CmbEntryFinYear.SelectedIndex = 0; }
            //The main portfolio, not whichever code sorts first - that is AB, which is dormant.
            //Named the same way the currency below it is, and falling back the same way if it is
            //ever not on the list.
            if (CmbEntryCode.Items.Contains("B")) { CmbEntryCode.Text = "B"; }
            else if (CmbEntryCode.Items.Count > 0) { CmbEntryCode.SelectedIndex = 0; }
            if (CmbEntryCurrency.Items.Contains("AUD")) { CmbEntryCurrency.Text = "AUD"; }
            else if (CmbEntryCurrency.Items.Count > 0) { CmbEntryCurrency.SelectedIndex = 0; }
        }

        //The code is what gets stored, but it is only five characters; the description is
        //shown beside it so the right portfolio is obvious without opening the setup page.
        private void Show_Entry_Description()
        {
            string TmpCode = CmbEntryCode.Text.Trim();
            if (TmpCode == "")
            {
                LblEntryDesc.Text = "";
                return;
            }

            string TmpDesc = "";
            Mdl1.Ssql = "select [Description] from TblETFStocksPortfolioCode where Portfolio_Code = '" + TmpCode + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                TmpDesc = Read_Text(reader["Description"]);
            }
            reader.Close();
            LblEntryDesc.Text = (TmpDesc == "" ? "-" : TmpDesc);
        }

        private void CmbEntryFinYear_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Apply_Defaults();
        }

        private void CmbEntryCode_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Show_Entry_Description();
            Apply_Defaults();
        }

        //The on-paper value and the three distribution figures are converted into this
        //currency, so choosing another one re-derives those four. Only while a new entry is
        //being made, though: a row loaded from the table keeps what was stored, and changing
        //its currency is taken as correcting the label rather than asking for new figures.
        private void CmbEntryCurrency_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            if (gvRecon.SelectedRows.Count > 0) { return; }

            try
            {
                string TmpStart;
                string TmpEnd;
                string TmpCode = CmbEntryCode.Text.Trim();
                if (TmpCode == "" || !Year_Range(CmbEntryFinYear.Text, out TmpStart, out TmpEnd))
                {
                    return;
                }

                Filling = true;
                Apply_Currency_Defaults(TmpCode, TmpStart, TmpEnd);
                Filling = false;

                Recalc_OnPaperPL();
                Recalc_DDYield();
                Recalc_RealPL();
                Show_Note();
            }
            catch (Exception ex)
            {
                Filling = false;
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        //---- reading the numbers -------------------------------------------------

        private double Box(TextBox parBox)
        {
            double d;
            if (double.TryParse(parBox.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out d))
            {
                return d;
            }
            return 0;
        }

        private void Set_Box(TextBox parBox, double parValue)
        {
            parBox.Text = Math.Round(parValue, 2).ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void Number_KeyPress(object sender, KeyPressEventArgs e)
        {
            TextBox TmpBox = sender as TextBox;

            //Mdl1.NumericKeyPress rejects a minus sign, but every figure here is a result that
            //can legitimately be negative - a loss, a capital loss, a negative percentage.
            if (e.KeyChar == '-')
            {
                if (TmpBox != null && TmpBox.SelectionStart == 0 && !TmpBox.Text.Contains("-"))
                {
                    return;
                }
                e.Handled = true;
                return;
            }

            short KeyAscii = (short)e.KeyChar;
            KeyAscii = Mdl1.NumericKeyPress(KeyAscii);
            e.KeyChar = (char)KeyAscii;
            if (KeyAscii == 0)
            {
                e.Handled = true;
            }
        }

        //---- the derived figures -------------------------------------------------
        //
        //Each box below re-derives from the ones above it and every one stays editable, so a
        //typed figure stands until something it depends on changes again.  The chain runs one
        //way only - Ending Investment feeds the profit figures, never the reverse - so setting
        //a box from here cascades safely rather than looping.

        private void Recalc_Ending()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtEndInv, Box(txtPrevInv) + Box(txtInvestment) - Box(txtSold));
            Calculating = false;
            Recalc_From_Ending();
        }

        private void Recalc_From_Ending()
        {
            Recalc_OnPaperPL();
            Recalc_DDYield();
            Recalc_RealPct();
        }

        private void Recalc_OnPaperPL()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtOnPaperPL, Box(txtOnPaperVal) - Box(txtEndInv));
            Calculating = false;
            Recalc_OnPaperPct();
        }

        //A percentage needs something to divide by; without it the answer is reported as zero
        //rather than left undefined.
        private double Percent_Of_Ending(double parValue)
        {
            double TmpEnding = Box(txtEndInv);
            if (TmpEnding > 0)
            {
                return parValue / TmpEnding * 100;
            }
            return 0;
        }

        private void Recalc_OnPaperPct()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtOnPaperPct, Percent_Of_Ending(Box(txtOnPaperPL)));
            Calculating = false;
        }

        private void Recalc_DDYield()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtDDYield, Percent_Of_Ending(Box(txtDD)));
            Calculating = false;
        }

        //What the year actually returned: the distributions it paid plus the capital gains,
        //less what the borrowing and the tax took back.  The capital gains it adds are the
        //**Capital Gains** box, not **Real Capital Gains** - the latter is recorded alongside
        //but no longer feeds this figure.
        private void Recalc_RealPL()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtRealPL, Box(txtDD) + Box(txtCapGainPaper) - Box(txtLoanInterest) - Box(txtTax));
            Calculating = false;
            Recalc_RealPct();
        }

        private void Recalc_RealPct()
        {
            if (Calculating) { return; }
            Calculating = true;
            Set_Box(txtRealPct, Percent_Of_Ending(Box(txtRealPL)));
            Calculating = false;
        }

        private void txtPrevInv_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_Ending();
        }

        private void txtInvestment_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_Ending();
        }

        private void txtSold_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_Ending();
        }

        private void txtEndInv_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_From_Ending();
        }

        private void txtOnPaperVal_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_OnPaperPL();
        }

        private void txtOnPaperPL_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_OnPaperPct();
        }

        private void txtDD_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_DDYield();
            Recalc_RealPL();
        }

        private void txtCapGainPaper_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_RealPL();
        }

        private void txtLoanInterest_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_RealPL();
        }

        private void txtTax_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_RealPL();
        }

        private void txtRealPL_TextChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }
            Recalc_RealPct();
        }

        //---- the defaults --------------------------------------------------------

        private bool Year_Range(string parName, out string parStart, out string parEnd)
        {
            parStart = "";
            parEnd = "";
            if (parName == null || parName.Trim() == "") { return false; }

            Mdl1.Ssql = "select [Start_Date], [End_Date] from TblFinancialYear where [Name] = '" + parName.Trim() + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            bool Found = false;
            if (reader.Read())
            {
                parStart = Read_Text(reader["Start_Date"]);
                parEnd = Read_Text(reader["End_Date"]);
                Found = (parStart != "" && parEnd != "");
            }
            reader.Close();
            return Found;
        }

        private double Sum_Between(string parTable, string parField, string parDateField,
                                   string parCode, string parStart, string parEnd, string parExtra)
        {
            double Result = 0;
            Mdl1.Ssql = "select Sum(" + parField + ") as N from " + parTable
                      + " where [Portfolio_Code] = '" + parCode + "'"
                      + " and " + parDateField + " >= '" + parStart + "'"
                      + " and " + parDateField + " <= '" + parEnd + "'"
                      + parExtra;
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                Result = Read_Double(reader["N"]);
            }
            reader.Close();
            return Result;
        }

        //What the year's sales took out of the investment, read from the holdings they closed
        //rather than from the sale rows.  Every sale dated inside the year for this portfolio is
        //found first, and the purchase lots carrying its Sale_Id are the holdings that sale sold;
        //their Original_Total_Cost_Base is what those holdings originally cost, and that cost is
        //the money that leaves the investment when they go.
        //
        //Sale_Id is the join between the two tables.  The subquery insists on one that is
        //actually filled in: a lot still held carries Null there, which can never match, but a
        //blank would match a blank and sweep every unsold holding into the total.
        private double Sold_Cost_Base(string parCode, string parStart, string parEnd)
        {
            double Result = 0;
            Mdl1.Ssql = "select Sum([Original_Total_Cost_Base]) as N from TblETFStocksPurchase"
                      + " where [Sale_Id] In ("
                      + "select [Sale_Id] from TblETFStocksSale"
                      + " where [Portfolio_Code] = '" + parCode + "'"
                      + " and [Trans_Date] >= '" + parStart + "'"
                      + " and [Trans_Date] <= '" + parEnd + "'"
                      + " and [Sale_Id] <> ''"
                      + " group by [Sale_Id])";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                Result = Read_Double(reader["N"]);
            }
            reader.Close();
            return Result;
        }

        //Last year's closing position becomes this year's opening one.  The preceding year is
        //the one whose End_Date falls latest before this year starts.
        //
        //That position is Ending Investment *plus* the distributions that year put back into
        //holdings.  Reinvested income bought units, so it is invested money from the moment it
        //was paid - but it never passed through the portfolio as a deposit, so Investment never
        //counted it and Ending Investment does not carry it.  Opening on Ending Investment alone
        //therefore started each year short by every dollar the one before it had reinvested, and
        //the shortfall compounded: the understated close became the next year's understated open.
        private double Previous_Closing(string parYear, string parCode, string parStart)
        {
            string TmpPrevYear = "";
            Mdl1.Ssql = "select top 1 [Name] from TblFinancialYear where [End_Date] < '" + parStart + "'"
                      + " order by [End_Date] Desc";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                TmpPrevYear = Read_Text(reader["Name"]);
            }
            reader.Close();
            if (TmpPrevYear == "") { return 0; }

            double Result = 0;
            Mdl1.Ssql = "select [Ending_Investment], [Total_DistributionDividend_Reinvested]"
                      + " from TblETFStocksFinancialYear"
                      + " where [Financial_Year] = '" + TmpPrevYear + "'"
                      + " and [Portfolio_Code] = '" + parCode + "'";
            cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                //Both come off the one row, so they are in the one currency and can be added
                //without asking what that currency is.  A row written before the reinvested
                //column existed holds Null there, which Read_Double answers as nothing.
                Result = Read_Double(reader["Ending_Investment"])
                       + Read_Double(reader["Total_DistributionDividend_Reinvested"]);
            }
            reader.Close();
            return Result;
        }

        //The price to value a holding at, in order of preference: the latest one inside the
        //year, then the last one before it, then the first one after it.  A ticker with no
        //price at all anywhere is worth nothing here rather than being guessed at.  The
        //currency the price is quoted in comes back with it, so it can be converted.
        private double Price_For_Year(string parTicker, string parStart, string parEnd,
                                      out string parCurr)
        {
            parCurr = "";
            string[] Clauses = new string[] {
                " and Price_Date >= '" + parStart + "' and Price_Date <= '" + parEnd + "' order by Price_Date Desc",
                " and Price_Date < '" + parStart + "' order by Price_Date Desc",
                " and Price_Date > '" + parEnd + "' order by Price_Date Asc" };

            for (int Pass = 0; Pass < Clauses.Length; Pass++)
            {
                Mdl1.Ssql = "select top 1 [Price], [Currency] from TblETFStocksPrice"
                          + " where Full_Ticker = '" + parTicker + "'"
                          + Clauses[Pass];
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                OleDbDataReader reader = cmd.ExecuteReader();
                bool Found = false;
                double TmpPrice = 0;
                if (reader.Read())
                {
                    TmpPrice = Read_Double(reader["Price"]);
                    parCurr = Read_Text(reader["Currency"]);
                    Found = true;
                }
                reader.Close();
                if (Found)
                {
                    return TmpPrice;
                }
            }
            return 0;
        }

        //What the units still held were worth at the year end: every ticker still open in this
        //portfolio and bought on or before the year closed, valued at the price above.  Buying
        //after the year end cannot count towards that year, hence the cut-off on Trans_Date.
        //Each ticker is converted out of its price's currency into parCurr before the tickers
        //are added together - an AUD holding and a USD one cannot be summed as they stand.
        private double On_Paper_Value(string parCode, string parStart, string parEnd, string parCurr)
        {
            List<string> Tickers = new List<string>();
            List<double> Units = new List<double>();

            Mdl1.Ssql = "select Full_Ticker, Sum(Unit) as N from TblETFStocksPurchase"
                      + " where [Portfolio_Code] = '" + parCode + "' and Is_Sold = False"
                      + " and Trans_Date <= '" + parEnd + "'"
                      + " group by Full_Ticker";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Tickers.Add(Read_Text(reader["Full_Ticker"]));
                Units.Add(Read_Double(reader["N"]));
            }
            reader.Close();

            double Total = 0;
            for (int i = 0; i < Tickers.Count; i++)
            {
                if (Units[i] == 0) { continue; }
                string TmpPriceCurr;
                double TmpPrice = Price_For_Year(Tickers[i], parStart, parEnd, out TmpPriceCurr);
                Total += Math.Round(Convert_To(Units[i] * TmpPrice, TmpPriceCurr, parCurr), 2);
            }
            return Math.Round(Total, 2);
        }

        //What the portfolio was paid inside the window, in parCurr.  Each payment is taken at its
        //Total_Amount_In_AUD - the AUD figure entered against it on ETF/Stock Distribution/
        //Dividend - rather than its Total_Amount re-converted, so a USD dividend counts at the AUD
        //that actually arrived.  That AUD is then moved into parCurr only if parCurr is something
        //else.  A payment with nothing in Total_Amount_In_AUD falls back on its Total_Amount out
        //of its own currency, the way every payment used to be counted, so it is never read as
        //nil.  Both parts come from one grouped read, closed before any rate is looked up.
        private double Sum_Payments_In(string parCode, string parStart, string parEnd,
                                       string parExtra, string parCurr)
        {
            List<double> Aud = new List<double>();
            List<double> Raw = new List<double>();
            List<string> Currs = new List<string>();

            Mdl1.Ssql = "select [Currency] as C,"
                      + " Sum(IIf(IsNull([Total_Amount_In_AUD]), 0, [Total_Amount_In_AUD])) as A,"
                      + " Sum(IIf(IsNull([Total_Amount_In_AUD]), [Total_Amount], 0)) as R"
                      + " from TblETFStocksDistributionDividend"
                      + " where [Portfolio_Code] = '" + parCode + "'"
                      + " and Pay_Date >= '" + parStart + "'"
                      + " and Pay_Date <= '" + parEnd + "'"
                      + parExtra
                      + " group by [Currency]";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Aud.Add(Read_Double(reader["A"]));
                Raw.Add(Read_Double(reader["R"]));
                Currs.Add(Read_Text(reader["C"]));
            }
            reader.Close();

            double Result = 0;
            for (int i = 0; i < Aud.Count; i++)
            {
                Result += Convert_To(Aud[i], "AUD", parCurr);
                Result += Convert_To(Raw[i], Currs[i], parCurr);
            }
            return Math.Round(Result, 2);
        }

        //---- into the chosen currency --------------------------------------------
        //
        //TblCurrRate holds IDR per one unit, so a figure moves between two currencies by way
        //of the rupiah:
        //
        //    amount in To = amount x rate(From) / rate(To)
        //
        //The rate is the one for the month the financial year closes - these figures are where
        //the portfolio stood at the year end - and Mdl1.GetCurrRate falls back to the nearest
        //earlier (then later) rate when that month has none.  A price or payment with no
        //currency recorded is taken as AUD, the same rule the other ETF pages follow.
        private Dictionary<string, double> RateCache = new Dictionary<string, double>();
        private List<string> NoRate = new List<string>();
        private string RateMonth = "";

        private void Begin_Rates(string parEnd)
        {
            RateCache.Clear();
            NoRate.Clear();
            RateMonth = (parEnd.Length >= 6 ? parEnd.Substring(0, 6) : DateTime.Now.ToString("yyyyMM"));
        }

        //GetCurrRate answers 1 for a currency it has never heard of, which would look exactly
        //like a conversion that happened; asking the table directly tells the two apart, and a
        //currency with no rate at all is left unconverted and named in the note.
        private double Rate_Of(string parCurr)
        {
            if (parCurr == "IDR")
            {
                return 1;
            }
            double TmpRate;
            if (RateCache.TryGetValue(parCurr, out TmpRate))
            {
                return TmpRate;
            }

            bool Known = false;
            Mdl1.Ssql = "select top 1 Curr_Date from TblCurrRate where Curr_Code = '" + parCurr + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            Known = reader.Read();
            reader.Close();

            TmpRate = (Known ? Mdl1.GetCurrRate(parCurr, RateMonth) : 1);
            if (TmpRate <= 0) { TmpRate = 1; }
            if (!Known && !NoRate.Contains(parCurr)) { NoRate.Add(parCurr); }
            RateCache[parCurr] = TmpRate;
            return TmpRate;
        }

        private double Convert_To(double parAmount, string parFrom, string parTo)
        {
            string TmpFrom = (parFrom == null ? "" : parFrom.Trim().ToUpper());
            string TmpTo = (parTo == null ? "" : parTo.Trim().ToUpper());
            if (TmpFrom == "") { TmpFrom = "AUD"; }
            if (TmpTo == "") { TmpTo = "AUD"; }
            if (parAmount == 0 || TmpFrom == TmpTo)
            {
                return parAmount;
            }
            return parAmount * Rate_Of(TmpFrom) / Rate_Of(TmpTo);
        }

        private string Rate_Note()
        {
            if (NoRate.Count == 0)
            {
                return "";
            }
            return "   -   no currency rate on record for " + String.Join(", ", NoRate.ToArray())
                 + ", entry defaults left unconverted";
        }

        //The four defaults that depend on the chosen currency: what the holdings were worth at
        //the year end, and what they paid during it.
        private void Apply_Currency_Defaults(string parCode, string parStart, string parEnd)
        {
            string TmpCurr = CmbEntryCurrency.Text.Trim();
            Begin_Rates(parEnd);

            Set_Box(txtOnPaperVal, On_Paper_Value(parCode, parStart, parEnd, TmpCurr));
            //each payment at the AUD recorded against it - see Sum_Payments_In
            Set_Box(txtDD, Sum_Payments_In(parCode, parStart, parEnd, "", TmpCurr));
            Set_Box(txtDDReinv, Sum_Payments_In(parCode, parStart, parEnd, " and [Is_Reinvested] = True", TmpCurr));
            Set_Box(txtDDNotReinv, Sum_Payments_In(parCode, parStart, parEnd, " and [Is_Reinvested] = False", TmpCurr));
        }

        //What the portfolio is holding as cash rather than as investments. A running figure,
        //not a per-year one - TblETFStocksPortfolio keeps one row per portfolio code with no date
        //on it - so it is the cash as things stand, whichever year is selected.
        private double Portfolio_Cash(string parCode)
        {
            if (parCode == "")
            {
                return 0;
            }
            double Result = 0;
            Mdl1.Ssql = "select [Cash] from TblETFStocksPortfolio where Portfolio_Code = '" + parCode + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                Result = Read_Double(reader["Cash"]);
            }
            reader.Close();
            return Result;
        }

        //Fills the entry area with what the rest of the database already knows about this year
        //and portfolio.  Every one of these stays editable afterwards.
        private void Apply_Defaults()
        {
            try
            {
                string TmpYear = CmbEntryFinYear.Text.Trim();
                string TmpCode = CmbEntryCode.Text.Trim();
                string TmpStart;
                string TmpEnd;

                Filling = true;
                NoRate.Clear();
                if (TmpYear == "" || TmpCode == "" || !Year_Range(TmpYear, out TmpStart, out TmpEnd))
                {
                    Set_Box(txtPrevInv, 0); Set_Box(txtInvestment, 0); Set_Box(txtSold, 0);
                    Set_Box(txtOnPaperVal, 0); Set_Box(txtDD, 0); Set_Box(txtDDReinv, 0);
                    Set_Box(txtDDNotReinv, 0); Set_Box(txtCapGainPaper, 0); Set_Box(txtCapGainReal, 0);
                    Set_Box(txtLoanInterest, 0); Set_Box(txtTax, 0);
                }
                else
                {
                    Set_Box(txtPrevInv, Previous_Closing(TmpYear, TmpCode, TmpStart));
                    //Amount is always stored positive, with the direction in Investment_Type,
                    //so the two signs have to be summed apart and subtracted - adding the
                    //column outright would count a withdrawal as money going in.
                    //
                    //The portfolio's Cash is then taken off. What was paid in is not all of it
                    //invested: whatever is still sitting as cash has not bought anything, and
                    //this figure is meant to be what actually went into holdings. The page used
                    //to carry a label asking for that subtraction to be done by hand.
                    //
                    //What the year's sales brought in is then added back.  Selling a holding is
                    //recorded twice over: the proceeds come out of the portfolio as a withdrawal,
                    //and the cost of the lots it closed leaves again through Sold Amount below.
                    //Without this term the one sale is counted against the year on both sides.
                    Set_Box(txtInvestment,
                        Sum_Between("TblETFStocksPortfolioInvestment", "[Amount]", "Investment_Date",
                                    TmpCode, TmpStart, TmpEnd, " and [Investment_Type] = '+'")
                      - Sum_Between("TblETFStocksPortfolioInvestment", "[Amount]", "Investment_Date",
                                    TmpCode, TmpStart, TmpEnd, " and [Investment_Type] = '-'")
                      - Portfolio_Cash(TmpCode)
                      + Sum_Between("TblETFStocksSale", "[Selling_Total_Amount]", "Trans_Date",
                                    TmpCode, TmpStart, TmpEnd, ""));
                    //What the sales inside the year took out of the investment: the original cost of the
                    //holdings they closed, found through each sale's own purchase lots.
                    Set_Box(txtSold, Sold_Cost_Base(TmpCode, TmpStart, TmpEnd));
                    //converted into the currency chosen in the entry area
                    Apply_Currency_Defaults(TmpCode, TmpStart, TmpEnd);
                    Set_Box(txtCapGainPaper, Sum_Between("TblETFStocksSale", "[Profit_Or_Loss_On_Paper]",
                                                         "Trans_Date", TmpCode, TmpStart, TmpEnd, ""));
                    Set_Box(txtCapGainReal, Sum_Between("TblETFStocksSale", "[Real_Profit_Or_Loss]",
                                                        "Trans_Date", TmpCode, TmpStart, TmpEnd, ""));
                    Set_Box(txtLoanInterest, 0);
                    Set_Box(txtTax, 0);
                }
                Filling = false;

                //everything derived follows from the figures just placed
                Recalc_Ending();
                Recalc_RealPL();
                Show_Note();
            }
            catch (Exception ex)
            {
                Filling = false;
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        //---- saving --------------------------------------------------------------

        //Financial_Year and Portfolio_Code together identify a reconciliation - one per
        //portfolio per year - so they are what Add checks against and Update and Delete match on.
        private bool Entry_Exists(string parYear, string parCode)
        {
            Mdl1.Ssql = "select [Financial_Year] from TblETFStocksFinancialYear"
                      + " where [Financial_Year] = '" + parYear + "' and [Portfolio_Code] = '" + parCode + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            bool Found = reader.HasRows;
            reader.Close();
            return Found;
        }

        private bool Validate_Entry(out string parYear, out string parCode)
        {
            parYear = CmbEntryFinYear.Text.Trim();
            parCode = CmbEntryCode.Text.Trim();

            if (parYear == "")
            {
                MessageBox.Show("Financial Year must be selected ! Please set one up first in Financial Year Setup.", "Error Message");
                return false;
            }
            if (parCode == "")
            {
                MessageBox.Show("Portfolio Code must be selected ! Please set one up first in ETF/Stock Portfolio Code Setup.", "Error Message");
                return false;
            }
            if (CmbEntryCurrency.Text.Trim() == "")
            {
                MessageBox.Show("Currency must be selected !", "Error Message");
                return false;
            }
            return true;
        }

        private string Num(TextBox parBox)
        {
            return Math.Round(Box(parBox), 2).ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void CmdAdd_Click(object sender, EventArgs e)
        {
            try
            {
                string TmpYear;
                string TmpCode;
                if (!Validate_Entry(out TmpYear, out TmpCode)) { return; }

                if (Entry_Exists(TmpYear, TmpCode))
                {
                    MessageBox.Show(TmpCode + " already has a reconciliation for " + TmpYear
                        + ". Use Update to change it.", "Error Message");
                    return;
                }

                Mdl1.Ssql = "Insert into TblETFStocksFinancialYear ([Financial_Year], [Portfolio_Code], [Currency],"
                          + " [Previous_Investment], [Investment], [Sold_Amount], [Ending_Investment],"
                          + " [On_Paper_Ending_Value], [Unrealised_Profit_Or_Loss], [Percentage_Unrealised_Profit_Or_Loss],"
                          + " [Total_DistributionDividend], [Total_DistributionDividend_Yield],"
                          + " [Total_DistributionDividend_Reinvested], [Total_DistributionDividend_Not_Reinvested],"
                          + " [Capital_Gains], [Real_Capital_Gains], [Investment_Loan_Interest], [Tax],"
                          + " [Realised_Profit_Or_Loss], [Percentage_Realised_Profit_Or_Loss]) values ("
                          + "'" + TmpYear + "', '" + TmpCode + "', '" + CmbEntryCurrency.Text.Trim() + "', "
                          + Num(txtPrevInv) + ", " + Num(txtInvestment) + ", " + Num(txtSold) + ", "
                          + Num(txtEndInv) + ", " + Num(txtOnPaperVal) + ", " + Num(txtOnPaperPL) + ", "
                          + Num(txtOnPaperPct) + ", " + Num(txtDD) + ", " + Num(txtDDYield) + ", "
                          + Num(txtDDReinv) + ", " + Num(txtDDNotReinv) + ", " + Num(txtCapGainPaper) + ", "
                          + Num(txtCapGainReal) + ", " + Num(txtLoanInterest) + ", " + Num(txtTax) + ", "
                          + Num(txtRealPL) + ", " + Num(txtRealPct) + ")";
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Create successfully for " + TmpCode + " in " + TmpYear, "Success");
                Show_Saved(TmpYear);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        private void CmdUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                string TmpYear;
                string TmpCode;
                if (!Validate_Entry(out TmpYear, out TmpCode)) { return; }

                if (!Entry_Exists(TmpYear, TmpCode))
                {
                    MessageBox.Show("No reconciliation found for " + TmpCode + " in " + TmpYear
                        + ". Use Add to create one.", "Error Message");
                    return;
                }

                Mdl1.Ssql = "Update TblETFStocksFinancialYear set "
                          + "[Currency] = '" + CmbEntryCurrency.Text.Trim() + "', "
                          + "[Previous_Investment] = " + Num(txtPrevInv) + ", "
                          + "[Investment] = " + Num(txtInvestment) + ", "
                          + "[Sold_Amount] = " + Num(txtSold) + ", "
                          + "[Ending_Investment] = " + Num(txtEndInv) + ", "
                          + "[On_Paper_Ending_Value] = " + Num(txtOnPaperVal) + ", "
                          + "[Unrealised_Profit_Or_Loss] = " + Num(txtOnPaperPL) + ", "
                          + "[Percentage_Unrealised_Profit_Or_Loss] = " + Num(txtOnPaperPct) + ", "
                          + "[Total_DistributionDividend] = " + Num(txtDD) + ", "
                          + "[Total_DistributionDividend_Yield] = " + Num(txtDDYield) + ", "
                          + "[Total_DistributionDividend_Reinvested] = " + Num(txtDDReinv) + ", "
                          + "[Total_DistributionDividend_Not_Reinvested] = " + Num(txtDDNotReinv) + ", "
                          + "[Capital_Gains] = " + Num(txtCapGainPaper) + ", "
                          + "[Real_Capital_Gains] = " + Num(txtCapGainReal) + ", "
                          + "[Investment_Loan_Interest] = " + Num(txtLoanInterest) + ", "
                          + "[Tax] = " + Num(txtTax) + ", "
                          + "[Realised_Profit_Or_Loss] = " + Num(txtRealPL) + ", "
                          + "[Percentage_Realised_Profit_Or_Loss] = " + Num(txtRealPct)
                          + " where [Financial_Year] = '" + TmpYear + "' and [Portfolio_Code] = '" + TmpCode + "'";
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Update successfully for " + TmpCode + " in " + TmpYear, "Success");
                Show_Saved(TmpYear);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        private void CmdDel_Click(object sender, EventArgs e)
        {
            try
            {
                string TmpYear;
                string TmpCode;
                if (!Validate_Entry(out TmpYear, out TmpCode)) { return; }

                if (!Entry_Exists(TmpYear, TmpCode))
                {
                    MessageBox.Show("No reconciliation found for " + TmpCode + " in " + TmpYear, "Error Message");
                    return;
                }

                Mdl1.Ssql = "Delete from TblETFStocksFinancialYear"
                          + " where [Financial_Year] = '" + TmpYear + "' and [Portfolio_Code] = '" + TmpCode + "'";
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Delete successfully for " + TmpCode + " in " + TmpYear, "Success");
                Show_Saved(TmpYear);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        //A row just saved may not be under the year the table is showing; move the table to it
        //rather than leaving the user looking at an unchanged list.
        private void Show_Saved(string parYear)
        {
            Filling = true;
            if (CmbFinYear.Items.Contains(parYear))
            {
                CmbFinYear.Text = parYear;
            }
            Filling = false;
            Get_Data();
        }

        private void CmdClear_Click(object sender, EventArgs e)
        {
            Filling = true;
            gvRecon.ClearSelection();
            Filling = false;
            Apply_Defaults();
        }

        //Clicking a row in the table loads that reconciliation as it was stored
        private void gvRecon_SelectionChanged(object sender, EventArgs e)
        {
            if (Filling) { return; }

            DataGridViewRow Row = null;
            if (gvRecon.SelectedRows.Count > 0) { Row = gvRecon.SelectedRows[0]; }
            else { Row = gvRecon.CurrentRow; }
            if (Row == null || Row.Tag == null) { return; }

            string[] o = (string[])Row.Tag;

            Filling = true;
            if (CmbEntryFinYear.Items.Contains(o[0])) { CmbEntryFinYear.Text = o[0]; }
            if (CmbEntryCode.Items.Contains(o[1])) { CmbEntryCode.Text = o[1]; }
            if (o[2] != "" && !CmbEntryCurrency.Items.Contains(o[2])) { CmbEntryCurrency.Items.Add(o[2]); }
            if (o[2] != "") { CmbEntryCurrency.Text = o[2]; }
            txtPrevInv.Text = o[3];
            txtInvestment.Text = o[4];
            txtSold.Text = o[5];
            txtEndInv.Text = o[6];
            txtOnPaperVal.Text = o[7];
            txtOnPaperPL.Text = o[8];
            txtOnPaperPct.Text = o[9];
            txtDD.Text = o[10];
            txtDDYield.Text = o[11];
            txtDDReinv.Text = o[12];
            txtDDNotReinv.Text = o[13];
            txtCapGainPaper.Text = o[14];
            txtCapGainReal.Text = o[15];
            txtLoanInterest.Text = o[16];
            txtTax.Text = o[17];
            txtRealPL.Text = o[18];
            txtRealPct.Text = o[19];
            Filling = false;

            Show_Entry_Description();
        }

        private void CmdBack_Click(object sender, EventArgs e)
        {
            Main_Form Main_Form = new Main_Form();
            Main_Form.Show();
            this.Close();
        }
    }
}
