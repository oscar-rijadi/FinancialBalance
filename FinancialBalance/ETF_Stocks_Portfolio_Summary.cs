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
using System.IO;
using System.Runtime.InteropServices;
using Excel = Microsoft.Office.Interop.Excel;

namespace FinancialBalance
{
    public partial class ETF_Stocks_Portfolio_Summary : Form
    {
        bool Filling;

        //Index-aligned with CmbPortfolio: entry 0 is "All" and carries no flag code.
        //Held as a list rather than looked up by description, because descriptions
        //are not unique in TblETFStocksPortfolioCode.
        List<string> FlagCodes = new List<string>();

        //tickers the current portfolio actually holds, feeding the Full Ticker dropdown
        List<string> SummaryTickers = new List<string>();

        public ETF_Stocks_Portfolio_Summary()
        {
            InitializeComponent();
        }

        private void ETF_Stocks_Portfolio_Summary_Load(object sender, EventArgs e)
        {
            Filling = true;
            Fill_Portfolio();
            Filling = false;

            Refresh_All();
        }

        //"All" plus one entry per purchase flag, showing its description
        private void Fill_Portfolio()
        {
            CmbPortfolio.Items.Clear();
            FlagCodes.Clear();

            CmbPortfolio.Items.Add("All");
            FlagCodes.Add(null);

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
                FlagCodes.Add(TmpCode);
            }
            reader.Close();

            CmbPortfolio.Text = "All";
        }

        private void CmbPortfolio_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            Refresh_All();
        }

        //With Main Only ticked, only purchases whose flag is marked Is_Main count.  A purchase
        //with no flag at all is excluded too, since it belongs to no main portfolio.
        private string Main_Filter()
        {
            if (!chkMainOnly.Checked)
            {
                return "";
            }
            return " and [Portfolio_Code] In (select Portfolio_Code from TblETFStocksPortfolioCode where [Is_Main] = True)";
        }

        private void chkMainOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            //the portfolio list itself changes, so rebuild from the top
            Filling = true;
            Fill_Portfolio();
            Filling = false;
            Refresh_All();
        }

        //Changing portfolio rebuilds the holdings list, so the ticker choice resets to All
        private void Refresh_All()
        {
            Get_Data();
            Fill_Ticker();
            Show_View();
        }

        private void Fill_Ticker()
        {
            Filling = true;
            CmbTicker.Items.Clear();
            CmbTicker.Items.Add("All");
            for (int i = 0; i < SummaryTickers.Count; i++)
            {
                CmbTicker.Items.Add(SummaryTickers[i]);
            }
            CmbTicker.Text = "All";
            Filling = false;
        }

        private void CmbTicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Filling)
            {
                return;
            }
            //Coming back to All reveals the summary grid again, but on its own that leaves the
            //note beside it still saying what the single-ticker view wrote - and the note now
            //carries which currencies could not be converted, which is not a thing to leave
            //stale over a table it no longer describes. So the summary is rebuilt, not just
            //shown. Refresh_All has already built it by the time it calls Show_View, which is
            //why this sits here rather than in there.
            if (CmbTicker.Text.Trim() == "" || CmbTicker.Text.Trim() == "All")
            {
                Get_Data();
            }
            Show_View();
        }

        //All  -> the per-ticker summary and its totals
        //ticker -> the individual purchases behind that one holding
        private void Show_View()
        {
            bool ShowAll = (CmbTicker.Text.Trim() == "" || CmbTicker.Text.Trim() == "All");

            gvSummary.Visible = ShowAll;
            LblTotInvCap.Visible = ShowAll;
            LblTotInv.Visible = ShowAll;
            LblTotCurCap.Visible = ShowAll;
            LblTotCur.Visible = ShowAll;
            LblTotPLCap.Visible = ShowAll;
            LblTotPL.Visible = ShowAll;
            LblTotPctCap.Visible = ShowAll;
            LblTotPct.Visible = ShowAll;

            gvDetail.Visible = !ShowAll;
            LblDTotUnitCap.Visible = !ShowAll;
            LblDTotUnit.Visible = !ShowAll;
            LblDGrandTCBCap.Visible = !ShowAll;
            LblDGrandTCB.Visible = !ShowAll;
            LblDGrandTRCBCap.Visible = !ShowAll;
            LblDGrandTRCB.Visible = !ShowAll;
            LblDAvgCostCap.Visible = !ShowAll;
            LblDAvgCost.Visible = !ShowAll;
            LblDCurPriceCap.Visible = !ShowAll;
            LblDCurPrice.Visible = !ShowAll;
            LblDPriceDiffCap.Visible = !ShowAll;
            LblDPriceDiff.Visible = !ShowAll;
            LblDTotPLCap.Visible = !ShowAll;
            LblDTotPL.Visible = !ShowAll;
            LblDTotPctCap.Visible = !ShowAll;
            LblDTotPct.Visible = !ShowAll;

            if (!ShowAll)
            {
                Get_Detail(CmbTicker.Text.Trim());
            }
        }

        private void Clear_Grid()
        {
            gvSummary.Rows.Clear();
            gvSummary.Columns.Clear();
            gvSummary.ColumnCount = 10;
            string[] names = new string[] { "Full Ticker", "Total Unit", "Total Investment",
                                            "Avg Cost Base per Unit", "Current Price",
                                            "Price Differences", "Total Current Amount",
                                            "Current Real Profit/Loss",
                                            "Percentage Current Real Profit/Loss",
                                            "Percentage from whole portfolio" };
            //A tenth column is what took this page past 900px wide.  Headings wrap at spaces
            //but not within a word, so the widest single word sets the floor : "Differences"
            //wants 89 and "Profit/Loss" 84, and ten columns of those do not fit.
            int[] weights = new int[] { 10, 9, 10, 11, 10, 11, 11, 12, 8, 8 };
            for (int i = 0; i < 10; i++)
            {
                gvSummary.Columns[i].Name = names[i];
                gvSummary.Columns[i].FillWeight = weights[i];
                if (i == 0)
                {
                    gvSummary.Columns[i].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                    gvSummary.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                }
                else
                {
                    gvSummary.Columns[i].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                    gvSummary.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        //Every figure on this page is in AUD, whatever currency it was stored in, so every
        //figure takes the sign. A negative reads -$12.34 rather than $-12.34.
        private string Money(double parValue)
        {
            if (parValue < 0)
            {
                return "-$" + Mdl1.FormatAmt(Math.Abs(parValue));
            }
            return "$" + Mdl1.FormatAmt(parValue);
        }

        //---- into Australian Dollar -------------------------------------------------
        //
        //TblCurrRate holds IDR per one unit of a currency, so a figure reaches AUD by way of
        //the rupiah, which is the pivot the whole application converts through:
        //
        //    AUD = amount x rate(currency) / rate(AUD)
        //
        //One month's rate is used for every figure on the page - today's - rather than the
        //rate of the day each lot was bought. That is what keeps the page's own arithmetic
        //true: investment plus profit still equals the current amount, and the per-unit
        //figures still reconcile with the totals. The cost of it is that a holding bought
        //when the dollar stood somewhere else shows no gain or loss from the currency having
        //moved since - the profit here is what the price did, not what the exchange rate did.
        private const string PageCurr = "AUD";

        //One rate per currency for the length of a refresh. Mdl1.GetCurrRate runs up to three
        //queries a call, and without this it would run them once per figure per row.
        private Dictionary<string, double> RateCache = new Dictionary<string, double>();
        private Dictionary<string, bool> RateKnown = new Dictionary<string, bool>();
        private List<string> NoRate = new List<string>();
        private string RateMonth = "";

        //Every rate a refresh could want, read before a single row of data is. The page converts
        //inside its read loops, and opening a second reader on the shared connection while the
        //first is still live is the one thing this connection will not stand - which is the same
        //reason the summary reads its aggregate out in full before it looks up any price.
        private void Begin_Rates()
        {
            RateCache.Clear();
            RateKnown.Clear();
            NoRate.Clear();
            RateMonth = DateTime.Now.ToString("yyyyMM");

            List<string> Codes = new List<string>();
            Codes.Add(PageCurr);
            Mdl1.Ssql = "select Curr_Code from TblCurrCode order by Curr_Code";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string TmpCode = (reader["Curr_Code"] == DBNull.Value ? "" : reader["Curr_Code"].ToString().Trim().ToUpper());
                if (TmpCode != "" && !Codes.Contains(TmpCode))
                {
                    Codes.Add(TmpCode);
                }
            }
            reader.Close();

            for (int i = 0; i < Codes.Count; i++)
            {
                Load_Rate(Codes[i]);
            }
        }

        //One currency's rate, and whether TblCurrRate holds anything for it at all. GetCurrRate
        //answers 1 for a currency it has never heard of, which would leave a figure unconverted
        //while looking exactly like one that needed no converting; asking the table directly is
        //what tells those two apart. Whether it is *said* waits until a figure actually needs it,
        //so a currency set up but never used raises nothing.
        private void Load_Rate(string parCurr)
        {
            if (RateCache.ContainsKey(parCurr))
            {
                return;
            }
            if (parCurr == "IDR")
            {
                //the pivot itself - one rupiah to the rupiah, and never a row to read
                RateCache[parCurr] = 1;
                RateKnown[parCurr] = true;
                return;
            }

            bool Known = Has_Rate(parCurr);
            double TmpRate = (Known ? Mdl1.GetCurrRate(parCurr, RateMonth) : 1);
            RateCache[parCurr] = (TmpRate <= 0 ? 1 : TmpRate);
            RateKnown[parCurr] = Known;
        }

        private bool Has_Rate(string parCurr)
        {
            bool Found = false;
            Mdl1.Ssql = "select top 1 Curr_Date from TblCurrRate where Curr_Code = '" + parCurr + "'";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            Found = reader.Read();
            reader.Close();
            return Found;
        }

        //Nothing here reads the database: it is called from inside the read loops, and every
        //rate it can answer with was loaded before those loops opened.
        private double Rate_Of(string parCurr)
        {
            string strCurr = (parCurr == null ? "" : parCurr.Trim().ToUpper());
            if (strCurr == "")
            {
                strCurr = PageCurr;
            }

            if (RateCache.ContainsKey(strCurr))
            {
                if (!RateKnown[strCurr] && !NoRate.Contains(strCurr))
                {
                    NoRate.Add(strCurr);
                }
                return RateCache[strCurr];
            }

            //a currency on a row but not in Currency Setup, so there can be no rate for it either
            if (!NoRate.Contains(strCurr))
            {
                NoRate.Add(strCurr);
            }
            return 1;
        }

        private double To_AUD(double parAmount, string parCurr)
        {
            string strCurr = (parCurr == null ? "" : parCurr.Trim().ToUpper());
            //nothing said is taken as already being in AUD, which is what an empty Currency has
            //always meant on the purchase pages
            if (strCurr == "" || strCurr == PageCurr)
            {
                return parAmount;
            }
            return parAmount * Rate_Of(strCurr) / Rate_Of(PageCurr);
        }

        //What the page says it is in, and any currency it could not convert
        private string Rate_Note()
        {
            if (NoRate.Count == 0)
            {
                return "";
            }
            return "   -   no currency rate on record for "
                 + String.Join(", ", NoRate.ToArray())
                 + ", shown unconverted";
        }

        private void Show_Page_Currency()
        {
            LblCurrency.Text = "All amounts are in Australian Dollar (" + PageCurr + "), at "
                             + DateTime.Now.ToString("MMM yyyy", new CultureInfo("en-AU")) + " rates";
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

        //Latest price for a ticker, or false when the ticker has never been priced.
        //The price carries a currency of its own, which the sync fills in from what Yahoo
        //quotes. It is usually the currency the holding was bought in but does not have to be,
        //so it is read rather than assumed - converting a price needs to know what it is in.
        private bool Get_Latest_Price(string parFullTicker, out double parPrice, out string parCurr)
        {
            parPrice = 0;
            parCurr = "";
            bool Found = false;

            Mdl1.Ssql = "select top 1 [Price], [Currency] from TblETFStocksPrice where Full_Ticker = '" + parFullTicker
                      + "' order by Price_Date Desc";
            OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
            OleDbDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                parPrice = Read_Double(reader["Price"]);
                parCurr = (reader["Currency"] == DBNull.Value ? "" : reader["Currency"].ToString().Trim());
                Found = true;
            }
            reader.Close();
            return Found;
        }

        //Only unsold holdings count towards a portfolio
        private void Get_Data()
        {
            try
            {
                Clear_Grid();
                Begin_Rates();

                string TmpFlagCode = null;
                int idx = CmbPortfolio.SelectedIndex;
                if (idx > 0 && idx < FlagCodes.Count)
                {
                    TmpFlagCode = FlagCodes[idx];
                }

                string TmpWhere = " where Is_Sold = False";
                if (TmpFlagCode != null)
                {
                    TmpWhere += " and [Portfolio_Code] = '" + TmpFlagCode + "'";
                }
                TmpWhere += Main_Filter();
                LblNote.Text = "Unsold holdings only"
                    + (TmpFlagCode == null ? "" : "  (flag " + TmpFlagCode + ")")
                    + (chkMainOnly.Checked ? "  (main portfolios only)" : "");

                double TotalInvestment = 0;
                double TotalCurrent = 0;
                double TotalProfit = 0;
                int Unpriced = 0;

                //read the aggregate first, so no reader is open while prices are looked up
                List<string> Tickers = new List<string>();
                List<string> Currs = new List<string>();
                List<double> TotUnits = new List<double>();
                List<double> TotInvs = new List<double>();
                List<double> AvgCosts = new List<double>();

                //a ticker is bought in one currency, so Max picks that one value
                Mdl1.Ssql = "select Full_Ticker, Max([Currency]) as Curr, Sum(Unit) as TotUnit,"
                          + " Sum(Real_Total_Cost_Base) as TotInv"
                          + " from TblETFStocksPurchase" + TmpWhere
                          + " group by Full_Ticker order by Full_Ticker";
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                OleDbDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    Tickers.Add(reader["Full_Ticker"].ToString().Trim());
                    Currs.Add(reader["Curr"] == DBNull.Value ? "" : reader["Curr"].ToString().Trim());
                    TotUnits.Add(Read_Double(reader["TotUnit"]));
                    TotInvs.Add(Read_Double(reader["TotInv"]));
                    //worked out below, once Total Investment is in AUD
                    AvgCosts.Add(0);
                }
                reader.Close();

                //First pass works out every figure and the portfolio totals. Every amount is put into
                //AUD before anything is derived from it, so a figure is never the difference between
                //two currencies - and the columns still add across.
                List<bool> PricedList = new List<bool>();
                List<double> Prices = new List<double>();
                List<double> Currents = new List<double>();
                List<double> Profits = new List<double>();
                List<double> Percents = new List<double>();

                for (int i = 0; i < Tickers.Count; i++)
                {
                    double TmpRawPrice;
                    string TmpPriceCurr;
                    bool Priced = Get_Latest_Price(Tickers[i], out TmpRawPrice, out TmpPriceCurr);

                    //the cost base comes from the purchase, the price from the price table - so each
                    //is converted out of the currency it was actually stored in
                    TotInvs[i] = Math.Round(To_AUD(TotInvs[i], Currs[i]), 2);

                    //Avg Cost Base per Unit is Total Investment / Total Unit - the two columns either
                    //side of it - so the row reads across: what was really paid, spread over every
                    //unit held.  Total Investment is Real_Total_Cost_Base, which is 0 on a reinvested
                    //lot, so units that arrived as a DRIP lower the average rather than counting at
                    //what they would have cost.  Worked from the AUD Total Investment, so it needs
                    //no conversion of its own.
                    AvgCosts[i] = (TotUnits[i] > 0 ? Math.Round(TotInvs[i] / TotUnits[i], 4) : 0);
                    double TmpPrice = (Priced ? Math.Round(To_AUD(TmpRawPrice, TmpPriceCurr), 4) : 0);

                    double TmpCurrent = 0;
                    double TmpProfit = 0;
                    double TmpPercent = 0;

                    if (Priced)
                    {
                        TmpCurrent = Math.Round(TotUnits[i] * TmpPrice, 2);
                        TmpProfit = Math.Round(TmpCurrent - TotInvs[i], 2);
                        if (TotInvs[i] > 0)
                        {
                            TmpPercent = (TmpProfit / TotInvs[i]) * 100;
                        }
                        TotalCurrent += TmpCurrent;
                        TotalProfit += TmpProfit;
                    }
                    else
                    {
                        Unpriced++;
                    }

                    TotalInvestment += TotInvs[i];

                    PricedList.Add(Priced);
                    Prices.Add(TmpPrice);
                    Currents.Add(TmpCurrent);
                    Profits.Add(TmpProfit);
                    Percents.Add(TmpPercent);
                }

                //second pass renders, now that the share of the whole portfolio is known
                for (int i = 0; i < Tickers.Count; i++)
                {
                    string[] row;

                    if (!PricedList[i])
                    {
                        //no price on record - the derived figures are unknown, not zero
                        //what a unit cost is known whether or not there is a price to compare it to
                        row = new string[] { Tickers[i], TotUnits[i].ToString("#,##0.0000"),
                                             Money(TotInvs[i]),
                                             Money(AvgCosts[i]),
                                             "-", "-", "-", "-", "-", "-" };
                        gvSummary.Rows.Add(row);
                        continue;
                    }

                    //what a unit has gained or lost since it was bought, the same figure the
                    //single-ticker view puts under its own grid
                    double TmpDiff = Math.Round(Prices[i] - AvgCosts[i], 4);

                    double TmpShare = 0;
                    if (TotalCurrent > 0)
                    {
                        TmpShare = (Currents[i] / TotalCurrent) * 100;
                    }

                    row = new string[] {
                        Tickers[i],
                        TotUnits[i].ToString("#,##0.0000"),
                        Money(TotInvs[i]),
                        Money(AvgCosts[i]),
                        Money(Prices[i]),
                        Money(TmpDiff),
                        Money(Currents[i]),
                        Money(Profits[i]),
                        Percents[i].ToString("#,##0.00") + " %",
                        TmpShare.ToString("#,##0.00") + " %"
                    };
                    gvSummary.Rows.Add(row);

                    //gain green, loss red, break-even left alone
                    int RowIdx = gvSummary.Rows.Count - 1;
                    Colour_Cell(gvSummary.Rows[RowIdx].Cells[5], TmpDiff);
                    Colour_Cell(gvSummary.Rows[RowIdx].Cells[7], Profits[i]);
                    Colour_Cell(gvSummary.Rows[RowIdx].Cells[8], Percents[i]);
                }

                Show_Totals(TotalInvestment, TotalCurrent, TotalProfit, Unpriced);
                Show_Page_Currency();

                gvSummary.ClearSelection();

                SummaryTickers.Clear();
                for (int i = 0; i < Tickers.Count; i++)
                {
                    SummaryTickers.Add(Tickers[i]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

        //Each total is the sum of its own column.  An unpriced holding has a known
        //investment but no current value, so it lifts the investment total only - the
        //note says so, because the three figures then no longer reconcile.
        private void Show_Totals(double parInvestment, double parCurrent, double parProfit, int parUnpriced)
        {
            double TmpPercent = 0;
            if (parInvestment > 0)
            {
                TmpPercent = (parProfit / parInvestment) * 100;
            }

            LblTotInv.Text = Money(parInvestment);
            LblTotCur.Text = Money(parCurrent);
            LblTotPL.Text = Money(parProfit);
            LblTotPct.Text = TmpPercent.ToString("#,##0.00") + " %";

            Colour_Label(LblTotPL, parProfit);
            Colour_Label(LblTotPct, TmpPercent);

            if (parUnpriced > 0)
            {
                LblNote.Text = LblNote.Text + "   -   " + parUnpriced.ToString()
                    + " holding(s) have no price and are excluded from the current amount and profit totals";
            }
            LblNote.Text = LblNote.Text + Rate_Note();
        }

        private void Colour_Label(Label parLabel, double parValue)
        {
            if (parValue < 0)
            {
                parLabel.ForeColor = System.Drawing.Color.Red;
            }
            else if (parValue > 0)
            {
                parLabel.ForeColor = System.Drawing.Color.Green;
            }
            else
            {
                parLabel.ForeColor = System.Drawing.Color.Black;
            }
        }

        //yyyyMMdd as stored, shown the way a person reads a date
        private string Format_Date(string parYyyyMMdd)
        {
            DateTime TmpDate;
            if (DateTime.TryParseExact(parYyyyMMdd, "yyyyMMdd", new CultureInfo("en-AU"),
                                       DateTimeStyles.None, out TmpDate))
            {
                return TmpDate.ToString("dd-MMM-yyyy", new CultureInfo("en-AU"));
            }
            return parYyyyMMdd;
        }

        private void Clear_Detail_Grid()
        {
            gvDetail.Rows.Clear();
            gvDetail.Columns.Clear();
            gvDetail.ColumnCount = 8;
            string[] names = new string[] { "Date", "Unit", "Cost Base Per Unit", "Fee",
                                            "Total Cost Base", "Real Total Cost Base",
                                            "Real Current Profit/Loss", "Portfolio Code" };
            int[] weights = new int[] { 12, 10, 14, 9, 13, 15, 17, 10 };
            for (int i = 0; i < 8; i++)
            {
                gvDetail.Columns[i].Name = names[i];
                gvDetail.Columns[i].FillWeight = weights[i];
                if (i == 0 || i == 7)
                {
                    gvDetail.Columns[i].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                    gvDetail.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                }
                else
                {
                    gvDetail.Columns[i].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                    gvDetail.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        //Every unsold purchase behind one ticker, under the same portfolio filter
        private void Get_Detail(string parFullTicker)
        {
            try
            {
                Clear_Detail_Grid();
                Begin_Rates();

                string TmpFlagCode = null;
                int idx = CmbPortfolio.SelectedIndex;
                if (idx > 0 && idx < FlagCodes.Count)
                {
                    TmpFlagCode = FlagCodes[idx];
                }

                double TmpRawPrice;
                string TmpPriceCurr;
                bool Priced = Get_Latest_Price(parFullTicker, out TmpRawPrice, out TmpPriceCurr);
                double TmpPrice = (Priced ? Math.Round(To_AUD(TmpRawPrice, TmpPriceCurr), 4) : 0);

                string TmpWhere = " where Is_Sold = False and Full_Ticker = '" + parFullTicker + "'";
                if (TmpFlagCode != null)
                {
                    TmpWhere += " and [Portfolio_Code] = '" + TmpFlagCode + "'";
                }
                TmpWhere += Main_Filter();

                LblNote.Text = "Unsold purchases of " + parFullTicker
                    + (TmpFlagCode == null ? "" : "  (flag " + TmpFlagCode + ")")
                    + (chkMainOnly.Checked ? "  (main portfolios only)" : "")
                    + (Priced ? "  -  latest price " + Money(TmpPrice)
                              : "  -  no price on record, profit/loss unknown");


                double TotUnit = 0;
                //Real_Total_Cost_Base converted lot by lot but not rounded, for the average: the All
                //view converts the summed figure once, and adding rounded conversions instead can
                //leave a holding in another currency a cent apart from it (SCHD did)
                double TotRealExact = 0;
                double TotCostBase = 0;
                double TotRealCostBase = 0;
                double TotProfit = 0;
                int RowCount = 0;

                Mdl1.Ssql = "select Trans_Date, [Currency], Unit, Cost_Base, Fee, Total_Cost_Base, Real_Total_Cost_Base, [Portfolio_Code]"
                          + " from TblETFStocksPurchase" + TmpWhere + " order by Trans_Date";
                OleDbCommand cmd = new OleDbCommand(Mdl1.Ssql, Mdl1.conn);
                OleDbDataReader reader = cmd.ExecuteReader();
                List<string[]> Rows = new List<string[]>();
                List<double> Profits = new List<double>();
                while (reader.Read())
                {
                    double TmpUnit = Read_Double(reader["Unit"]);
                    double TmpCostBase = Read_Double(reader["Cost_Base"]);
                    double TmpFee = Read_Double(reader["Fee"]);
                    double TmpTotal = Read_Double(reader["Total_Cost_Base"]);
                    double TmpRealTotal = Read_Double(reader["Real_Total_Cost_Base"]);
                    string TmpFlag = (reader["Portfolio_Code"] == DBNull.Value ? "" : reader["Portfolio_Code"].ToString().Trim());
                    string TmpCurr = (reader["Currency"] == DBNull.Value ? "" : reader["Currency"].ToString().Trim());
                    RowCount++;

                    //each lot is converted out of the currency it was bought in, before anything is
                    //taken away from it
                    TmpCostBase = Math.Round(To_AUD(TmpCostBase, TmpCurr), 4);
                    TmpFee = Math.Round(To_AUD(TmpFee, TmpCurr), 2);
                    TmpTotal = Math.Round(To_AUD(TmpTotal, TmpCurr), 2);
                    TotRealExact += To_AUD(TmpRealTotal, TmpCurr);
                    TmpRealTotal = Math.Round(To_AUD(TmpRealTotal, TmpCurr), 2);

                    double TmpProfit = 0;
                    string strProfit = "-";
                    if (Priced)
                    {
                        TmpProfit = Math.Round((TmpUnit * TmpPrice) - TmpRealTotal, 2);
                        strProfit = Money(TmpProfit);
                        TotProfit += TmpProfit;
                    }

                    Rows.Add(new string[] {
                        Format_Date(reader["Trans_Date"].ToString().Trim()),
                        TmpUnit.ToString("#,##0.0000"),
                        Money(TmpCostBase),
                        Money(TmpFee),
                        Money(TmpTotal),
                        Money(TmpRealTotal),
                        strProfit,
                        TmpFlag });
                    Profits.Add(TmpProfit);

                    TotUnit += TmpUnit;
                    TotCostBase += TmpTotal;
                    TotRealCostBase += TmpRealTotal;
                }
                reader.Close();

                for (int i = 0; i < Rows.Count; i++)
                {
                    gvDetail.Rows.Add(Rows[i]);
                    if (Priced)
                    {
                        Colour_Cell(gvDetail.Rows[gvDetail.Rows.Count - 1].Cells[6], Profits[i]);
                    }
                }
                gvDetail.ClearSelection();

                double TmpPercent = 0;
                if (TotRealCostBase > 0)
                {
                    TmpPercent = (TotProfit / TotRealCostBase) * 100;
                }

                LblDTotUnit.Text = TotUnit.ToString("#,##0.0000");

                //Real cost base / Total Unit - the same rule as the All view's column, which divides
                //Total Investment (the same Real_Total_Cost_Base, summed) by Total Unit - so the two
                //views agree on what a unit of this holding cost.  Reinvested lots carry no real
                //cost, so DRIP units lower the average.  The cost is the unrounded conversion,
                //rounded once to the cent, exactly as the All view arrives at its Total Investment.
                double TmpAvgCost = 0;
                if (TotUnit > 0)
                {
                    TmpAvgCost = Math.Round(Math.Round(TotRealExact, 2) / TotUnit, 4);
                }
                LblDAvgCost.Text = Money(TmpAvgCost);

                //the price the average is worth comparing against.  Already fetched at the top
                //of this method for the per-lot profit, so it is the same figure the rows use.
                LblDCurPrice.Text = (Priced ? Money(TmpPrice) : "-");

                //What a unit has gained or lost since it was bought, per unit.  The profit
                //totals below say the same thing in money across the whole holding; this says
                //it in the units the two figures above are quoted in, so the three read
                //together.  Without a price there is nothing to take the average from.
                if (Priced)
                {
                    double TmpDiff = Math.Round(TmpPrice - TmpAvgCost, 4);
                    LblDPriceDiff.Text = Money(TmpDiff);
                    Colour_Label(LblDPriceDiff, TmpDiff);
                }
                else
                {
                    LblDPriceDiff.Text = "-";
                    Colour_Label(LblDPriceDiff, 0);
                }
                LblDGrandTCB.Text = Money(TotCostBase);
                LblDGrandTRCB.Text = Money(TotRealCostBase);
                if (Priced)
                {
                    LblDTotPL.Text = Money(TotProfit);
                    LblDTotPct.Text = TmpPercent.ToString("#,##0.00") + " %";
                    Colour_Label(LblDTotPL, TotProfit);
                    Colour_Label(LblDTotPct, TmpPercent);
                }
                else
                {
                    LblDTotPL.Text = "-";
                    LblDTotPct.Text = "-";
                    Colour_Label(LblDTotPL, 0);
                    Colour_Label(LblDTotPct, 0);
                }

                LblNote.Text = LblNote.Text + Rate_Note();
                Show_Page_Currency();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error Message");
            }
        }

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

        //Anything the file system will not take in a name, out it goes
        private string Safe_Name(string parText)
        {
            string s = (parText == null ? "" : parText.Trim());
            if (s == "")
            {
                s = "none";
            }
            char[] bad = Path.GetInvalidFileNameChars();
            for (int i = 0; i < bad.Length; i++)
            {
                s = s.Replace(bad[i].ToString(), "");
            }
            return s;
        }

        //Whichever view is on screen is the one that gets exported, headings and all
        private DataGridView Active_Grid()
        {
            return (gvSummary.Visible ? gvSummary : gvDetail);
        }

        //Label/value pairs of whichever set of totals is on show
        private void Active_Totals(out List<string> parCaptions, out List<string> parValues)
        {
            parCaptions = new List<string>();
            parValues = new List<string>();

            if (gvSummary.Visible)
            {
                parCaptions.Add(LblTotInvCap.Text); parValues.Add(LblTotInv.Text);
                parCaptions.Add(LblTotCurCap.Text); parValues.Add(LblTotCur.Text);
                parCaptions.Add(LblTotPLCap.Text); parValues.Add(LblTotPL.Text);
                parCaptions.Add(LblTotPctCap.Text); parValues.Add(LblTotPct.Text);
            }
            else
            {
                parCaptions.Add(LblDTotUnitCap.Text); parValues.Add(LblDTotUnit.Text);
                parCaptions.Add(LblDAvgCostCap.Text); parValues.Add(LblDAvgCost.Text);
                parCaptions.Add(LblDCurPriceCap.Text); parValues.Add(LblDCurPrice.Text);
                parCaptions.Add(LblDPriceDiffCap.Text); parValues.Add(LblDPriceDiff.Text);
                parCaptions.Add(LblDGrandTCBCap.Text); parValues.Add(LblDGrandTCB.Text);
                parCaptions.Add(LblDGrandTRCBCap.Text); parValues.Add(LblDGrandTRCB.Text);
                parCaptions.Add(LblDTotPLCap.Text); parValues.Add(LblDTotPL.Text);
                parCaptions.Add(LblDTotPctCap.Text); parValues.Add(LblDTotPct.Text);
            }
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr parHwnd, out int parProcessId);

        //Every cell touched through Excel interop creates a COM object, and any one left
        //unreleased keeps an invisible EXCEL.EXE alive.  The sheet is therefore written as
        //a single array assignment through one Range, and the few objects that are created
        //are released by hand.  The process id is captured up front so a stubborn instance
        //can still be shut down afterwards.
        //The form's own Name leads the file name, so an export says which page it came from
        //before anything else.  Taken from this.Name rather than typed out, so it cannot drift
        //from the form it belongs to.  parExtension carries the dot.
        private string Export_Name(string parExtension)
        {
            return Safe_Name(this.Name)
                 + "_" + DateTime.Now.ToString("yyyyMMddHHmmss")
                 + "_" + Safe_Name(CmbPortfolio.Text)
                 + "_" + Safe_Name(CmbTicker.Text) + parExtension;
        }

        //The whole sheet as a rectangle of strings, laid out before anything is asked to write
        //it.  Both exports go through here, so the workbook and the Google Sheet are the same
        //sheet by construction rather than by two lots of layout code agreeing.
        //parTicker is what the sheet says it is for. It is passed in rather than read off the
        //dropdown so a per-ticker tab is headed with its own ticker, whatever the dropdown says.
        private List<string[]> Build_Sheet(string parTicker, out int parCols, out int parTotalsFrom,
                                           out int parTotalsTo, out int parHeadRow)
        {
            DataGridView grid = Active_Grid();
            List<string> Caps;
            List<string> Vals;
            Active_Totals(out Caps, out Vals);

            int Cols = grid.Columns.Count;
            if (Cols < 2)
            {
                Cols = 2;
            }

            List<string[]> Sheet = new List<string[]>();
            Sheet.Add(Line(Cols, "ETF/Stock Portfolio Summary"));
            Sheet.Add(Line(Cols));
            Sheet.Add(Line(Cols, "Portfolio", CmbPortfolio.Text.Trim()));
            Sheet.Add(Line(Cols, "Full Ticker", parTicker));
            Sheet.Add(Line(Cols, "Main Only", (chkMainOnly.Checked ? "Yes" : "No")));
            Sheet.Add(Line(Cols, "Generated", DateTime.Now.ToString("dd-MMM-yyyy HH:mm:ss")));
            if (LblNote.Text.Trim() != "")
            {
                Sheet.Add(Line(Cols, "Note", LblNote.Text.Trim()));
            }
            Sheet.Add(Line(Cols));

            //the aggregates sit above the table
            parTotalsFrom = Sheet.Count + 1;
            for (int i = 0; i < Caps.Count; i++)
            {
                Sheet.Add(Line(Cols, Caps[i], Vals[i]));
            }
            parTotalsTo = Sheet.Count;
            Sheet.Add(Line(Cols));

            parHeadRow = Sheet.Count + 1;
            string[] head = new string[Cols];
            for (int c = 0; c < grid.Columns.Count; c++)
            {
                head[c] = grid.Columns[c].Name;
            }
            Sheet.Add(head);

            for (int r = 0; r < grid.Rows.Count; r++)
            {
                string[] line = new string[Cols];
                for (int c = 0; c < grid.Columns.Count; c++)
                {
                    object v = grid.Rows[r].Cells[c].Value;
                    line[c] = (v == null ? "" : v.ToString());
                }
                Sheet.Add(line);
            }

            parCols = Cols;
            return Sheet;
        }

        //Everything from here down is the Excel half, taking where to write as a parameter so
        //the Drive button can send it to a temporary file instead of one the user chose.
        //Throws rather than reporting: the callers differ in what they say afterwards.
        //One laid-out sheet and the tab it belongs on.
        private class Tab
        {
            public string Name;
            public List<string[]> Rows;
            public int Cols;
            public int TotalsFrom;
            public int TotalsTo;
            public int HeadRow;
        }

        //Excel will not take a tab name longer than 31 characters, and refuses : \ / ? * [ ]
        //outright.  Full_Ticker is 31 in the database, so it only just fits and only if nothing
        //has to be escaped.  Names are made unique as well, since two that differ only in a
        //rejected character would otherwise collide and Excel would refuse the workbook.
        private string Tab_Name(string parWanted, List<string> parTaken)
        {
            string TmpName = (parWanted == null ? "" : parWanted.Trim());
            foreach (char Bad in new char[] { ':', '\\', '/', '?', '*', '[', ']' })
            {
                TmpName = TmpName.Replace(Bad, '-');
            }
            if (TmpName.Length > 31)
            {
                TmpName = TmpName.Substring(0, 31);
            }
            if (TmpName == "")
            {
                TmpName = "Sheet";
            }

            string TmpTry = TmpName;
            int TmpNext = 2;
            while (parTaken.Contains(TmpTry.ToUpper()))
            {
                string TmpSuffix = " (" + TmpNext.ToString() + ")";
                int TmpRoom = 31 - TmpSuffix.Length;
                TmpTry = (TmpName.Length > TmpRoom ? TmpName.Substring(0, TmpRoom) : TmpName) + TmpSuffix;
                TmpNext = TmpNext + 1;
            }
            parTaken.Add(TmpTry.ToUpper());
            return TmpTry;
        }

        //What goes into the workbook.  Whatever is on screen is always the first tab; when the
        //ticker is All, every holding follows as a tab of its own.
        //
        //Each of those is produced by putting the page into that ticker's view and reading it
        //back, rather than by a second query written for the purpose - so a tab shows exactly
        //what the user would see having chosen that ticker, and there is no second copy of the
        //logic to drift.  The page is put back as it was found before this returns.
        private List<Tab> Build_Tabs(bool parPerTicker)
        {
            List<Tab> Tabs = new List<Tab>();
            List<string> Taken = new List<string>();
            Tabs.Add(One_Tab(Tab_Name("Portfolio Summary", Taken), CmbTicker.Text.Trim()));

            if (!parPerTicker)
            {
                return Tabs;
            }

            //The detail view is driven directly rather than through the dropdown. Assigning to
            //Text on a DropDownList does nothing at all when the value is not among its items,
            //and it fails silently - which would leave a tab headed with one ticker sitting
            //over another ticker's rows. Which grid is showing is what Active_Grid and
            //Active_Totals read, so that is what gets set.
            bool TmpWasSummary = gvSummary.Visible;
            try
            {
                foreach (string Ticker in SummaryTickers)
                {
                    gvSummary.Visible = false;
                    gvDetail.Visible = true;
                    Get_Detail(Ticker);
                    Tabs.Add(One_Tab(Tab_Name(Ticker, Taken), Ticker));
                }
            }
            finally
            {
                gvSummary.Visible = TmpWasSummary;
                gvDetail.Visible = !TmpWasSummary;
                //puts the labels and the detail grid back to whatever the dropdown still says
                Show_View();
            }
            return Tabs;
        }

        private Tab One_Tab(string parName, string parTicker)
        {
            Tab Made = new Tab();
            Made.Name = parName;
            Made.Rows = Build_Sheet(parTicker, out Made.Cols, out Made.TotalsFrom,
                                    out Made.TotalsTo, out Made.HeadRow);
            return Made;
        }

        private void Write_Workbook(List<Tab> parTabs, string parPath)
        {
            Excel.Application app = null;
            Excel.Workbooks books = null;
            Excel.Workbook wb = null;
            Excel.Sheets sheets = null;
            Excel.Worksheet ws = null;
            Excel.Range all = null;
            Excel.Range one = null;
            Excel.Range cols = null;
            int ExcelPid = 0;

            try
            {
                app = new Excel.Application();
                app.Visible = false;
                app.DisplayAlerts = false;
                GetWindowThreadProcessId(new IntPtr(app.Hwnd), out ExcelPid);

                books = app.Workbooks;
                wb = books.Add();
                sheets = wb.Worksheets;

                for (int i = 0; i < parTabs.Count; i++)
                {
                Tab This = parTabs[i];
                List<string[]> Sheet = This.Rows;
                int Cols = This.Cols;
                int TotalsFrom = This.TotalsFrom;
                int TotalsTo = This.TotalsTo;
                int HeadRow = This.HeadRow;

                object[,] Data = new object[Sheet.Count, Cols];
                for (int r = 0; r < Sheet.Count; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        Data[r, c] = Sheet[r][c];
                    }
                }

                //a new workbook opens with one sheet; the rest are added after it, in order
                if (i == 0)
                {
                    ws = (Excel.Worksheet)sheets[1];
                }
                else
                {
                    ws = (Excel.Worksheet)sheets.Add(Type.Missing, sheets[sheets.Count],
                                                     Type.Missing, Type.Missing);
                }
                ws.Name = This.Name;

                all = ws.Range[ws.Cells[1, 1], ws.Cells[Sheet.Count, Cols]];
                //Written as text on purpose.  Left to itself Excel re-reads every value and
                //throws away the formatting the screen is showing : units lose their four
                //decimals, "-$76.05" comes back as red "($76.05)", and what is recognised as
                //a number at all depends on the machine's locale.  The export is meant to be
                //what the user is looking at, so the cells are kept exactly as displayed.
                all.NumberFormat = "@";
                all.Value2 = Data;

                one = ws.Range[ws.Cells[1, 1], ws.Cells[1, 1]];
                one.Font.Bold = true;
                one.Font.Size = 14;
                Marshal.ReleaseComObject(one);

                one = ws.Range[ws.Cells[TotalsFrom, 1], ws.Cells[TotalsTo, 2]];
                one.Font.Bold = true;
                Marshal.ReleaseComObject(one);

                one = ws.Range[ws.Cells[HeadRow, 1], ws.Cells[HeadRow, Cols]];
                one.Font.Bold = true;
                one.Interior.Color = System.Drawing.ColorTranslator.ToOle(System.Drawing.Color.Gainsboro);
                Marshal.ReleaseComObject(one);
                one = null;

                cols = ws.Columns;
                cols.AutoFit();

                //every tab creates its own COM objects, and one left behind keeps an invisible
                //EXCEL.EXE alive - so they are released here rather than only at the end
                Marshal.ReleaseComObject(cols);
                cols = null;
                Marshal.ReleaseComObject(all);
                all = null;
                Marshal.ReleaseComObject(ws);
                ws = null;
                }

                //the first tab is the one showing when it opens
                ws = (Excel.Worksheet)sheets[1];
                ws.Activate();

                wb.SaveAs(parPath, Excel.XlFileFormat.xlOpenXMLWorkbook);
                wb.Close(false);
                app.Quit();
            }
            finally
            {
                if (one != null) { Marshal.ReleaseComObject(one); }
                if (cols != null) { Marshal.ReleaseComObject(cols); }
                if (all != null) { Marshal.ReleaseComObject(all); }
                if (ws != null) { Marshal.ReleaseComObject(ws); }
                if (sheets != null) { Marshal.ReleaseComObject(sheets); }
                if (wb != null) { Marshal.ReleaseComObject(wb); }
                if (books != null) { Marshal.ReleaseComObject(books); }
                if (app != null) { Marshal.ReleaseComObject(app); }
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Kill_Excel(ExcelPid);
            }
        }

        //---- the two export buttons -----------------------------------------------
        //
        //Both build the same sheet. Excel asks where to put it and stops there; Drive writes it
        //to a temporary file and sends that on. Busy state is handled here rather than in
        //Write_Workbook because the two buttons disable different things.

        private void Busy(bool parBusy)
        {
            Cursor.Current = (parBusy ? Cursors.WaitCursor : Cursors.Default);
            CmdExcel.Enabled = !parBusy;
            CmdDrive.Enabled = !parBusy;
            CmdBack.Enabled = !parBusy;
        }

        private bool Anything_To_Export()
        {
            if (Active_Grid().Rows.Count == 0)
            {
                MessageBox.Show("There is nothing on screen to export.", "Error Message");
                return false;
            }
            return true;
        }

        private void CmdExcel_Click(object sender, EventArgs e)
        {
            if (!Anything_To_Export())
            {
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "Generate Excel";
            dlg.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
            dlg.FileName = Export_Name(".xlsx");
            dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            //the workbook is what is on screen and nothing more - the per-ticker tabs are a
            //Google Drive thing, since that file is meant to stand on its own
            List<Tab> Tabs = Build_Tabs(false);
            Busy(true);
            try
            {
                Write_Workbook(Tabs, dlg.FileName);
                MessageBox.Show("Excel file generated :" + Environment.NewLine + dlg.FileName, "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not generate the Excel file : " + ex.Message, "Error Message");
            }
            finally
            {
                Busy(false);
            }
        }

        //Names the tabs in the success dialog, so it is obvious whether the per-ticker ones went
        //in without having to open the Sheet to find out.
        private string Tabs_Said(List<Tab> parTabs)
        {
            if (parTabs == null || parTabs.Count == 0)
            {
                return "";
            }
            if (parTabs.Count == 1)
            {
                return "One tab : " + parTabs[0].Name;
            }
            List<string> Names = new List<string>();
            foreach (Tab One in parTabs)
            {
                Names.Add(One.Name);
            }
            return parTabs.Count.ToString() + " tabs : " + string.Join(", ", Names.ToArray());
        }

        //Builds the same workbook into a temporary file, signs in, uploads it as a Google Sheet
        //and throws the temporary file away. The user is never asked where to put it - that is
        //what the Excel button is for.
        private void CmdDrive_Click(object sender, EventArgs e)
        {
            if (!Anything_To_Export())
            {
                return;
            }
            if (!Google_Drive.Configured)
            {
                MessageBox.Show("Google Drive is not set up yet." + Environment.NewLine
                    + Environment.NewLine + Google_Drive.Setup_Hint(), "Error Message");
                return;
            }

            //With All chosen the Sheet carries the summary and then every holding on a tab of
            //its own; with one ticker chosen it is that ticker alone.
            bool TmpPerTicker = (CmbTicker.Text.Trim() == "" || CmbTicker.Text.Trim() == "All");

            //The same file every time, so the link keeps working and whoever it is shared with
            //sees the latest figures rather than collecting a new file per export.
            string TmpTitle = Google_Drive.Portfolio_Sheet_Name();
            string TmpPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                                                    Export_Name("") + ".xlsx");
            string TmpOldNote = LblNote.Text;

            List<Tab> Tabs = null;
            Busy(true);
            try
            {
                LblNote.Text = "Building the workbook ...";
                LblNote.Refresh();
                Tabs = Build_Tabs(TmpPerTicker);
                Write_Workbook(Tabs, TmpPath);

                LblNote.Text = "Waiting for you to sign in to Google in your browser ...";
                LblNote.Refresh();
                string TmpWhy;
                string TmpToken = Google_Drive.Sign_In(out TmpWhy);
                if (TmpToken == null)
                {
                    MessageBox.Show(TmpWhy, "Error Message");
                    return;
                }

                LblNote.Text = "Uploading to Google Drive ...";
                LblNote.Refresh();
                string TmpLink;
                bool TmpReplaced;
                int TmpDuplicates;
                string TmpHow;
                if (!Google_Drive.Upload(TmpToken, TmpPath, TmpTitle, out TmpLink, out TmpReplaced,
                                         out TmpDuplicates, out TmpHow, out TmpWhy))
                {
                    MessageBox.Show(TmpWhy, "Error Message");
                    return;
                }

                //only one of a set of same-named Sheets is being kept up to date; saying so
                //beats letting the others quietly go stale
                string TmpWarning = "";
                if (TmpDuplicates > 1)
                {
                    TmpWarning = Environment.NewLine + Environment.NewLine
                               + TmpDuplicates.ToString() + " Sheets carry this name."
                               + Environment.NewLine
                               + "The most recently changed one was updated; the rest were left"
                               + " alone and will now be out of date.";
                }

                DialogResult Response = MessageBox.Show(
                    (TmpReplaced ? "Google Sheet updated :" : "Google Sheet created :")
                    + Environment.NewLine + TmpTitle
                    + Environment.NewLine + "(" + TmpHow + ")"
                    + Environment.NewLine + Environment.NewLine
                    + Tabs_Said(Tabs)
                    + TmpWarning
                    + Environment.NewLine + Environment.NewLine + TmpLink
                    + Environment.NewLine + Environment.NewLine + "Open it now ?",
                    "Success", MessageBoxButtons.YesNo);
                if (Response == DialogResult.Yes)
                {
                    System.Diagnostics.Process.Start(TmpLink);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not generate to Google Drive : " + ex.Message, "Error Message");
            }
            finally
            {
                //the workbook was only ever a carrier for the upload
                try
                {
                    if (System.IO.File.Exists(TmpPath))
                    {
                        System.IO.File.Delete(TmpPath);
                    }
                }
                catch
                {
                    //a temp file left behind is not worth a second error on top of the first
                }
                LblNote.Text = TmpOldNote;
                Busy(false);
            }
        }

        private string[] Line(int parCols, string parA, string parB)
        {
            string[] r = new string[parCols];
            for (int i = 0; i < parCols; i++)
            {
                r[i] = "";
            }
            r[0] = parA;
            if (parCols > 1)
            {
                r[1] = parB;
            }
            return r;
        }

        private string[] Line(int parCols, string parA)
        {
            return Line(parCols, parA, "");
        }

        private string[] Line(int parCols)
        {
            return Line(parCols, "", "");
        }

        //Quit does not always end the process; this is the backstop so exports cannot
        //pile up invisible copies of Excel.
        private void Kill_Excel(int parPid)
        {
            if (parPid <= 0)
            {
                return;
            }
            try
            {
                System.Diagnostics.Process proc = System.Diagnostics.Process.GetProcessById(parPid);
                if (!proc.HasExited)
                {
                    proc.Kill();
                }
                proc.Dispose();
            }
            catch (Exception)
            {
                //already gone, which is the outcome we wanted anyway
            }
        }

        private void CmdBack_Click(object sender, EventArgs e)
        {
            Main_Form Main_Form = new Main_Form();
            Main_Form.Show();
            this.Close();
        }
    }
}
