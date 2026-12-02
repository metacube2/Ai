*&---------------------------------------------------------------------*
*& Report Z_MM_INFOSATZ_70953
*&---------------------------------------------------------------------*
*& Infosatz Lieferant 70953 (Trafag AG) / EKORG 1200 / Werk 1200 /
*& Infotyp 0 samt PB00 (A017) fuer neue fremdbeschaffte Materialien
*& in Werk 1200. Ersetzt das Laptop-Skript IC-InfosatzNeu.ps1.
*& Plan: saptasks/infosatz_70953_job/PLAN_2026-11-30.md (mit Nachtrag
*& 01.12.2026, Antworten Fabio).
*& Preisquelle VKORG 1100: Z999 Kunde 820 (A502), dann Z999 Preis-
*& liste 14 (A503), dann Z000 (A504); CHF -> EUR mit Kurstyp P zum
*& Stichtag. Z999 = Fall B (Teilsortiment SPEZ, ganze Mengenstaffel),
*& Z000 = Fall A (ohne Teilsortiment, nur KONP).
*& Toleranzen aus KNMT VKORG 1100, alle Vertriebswege und alle Kunden
*& (Fabio 02.12.2026): Eintraege 0/0 zaehlen nicht; genau eine Toleranz
*& -> uebernehmen; mehrere verschiedene -> 0/0 und in der Mail melden;
*& keine -> 0/0. Unbegrenzte Ueberlieferung (UEBTK) wird nie gesetzt.
*& S_RUECK (nur Dialog): Materialien als Rueckstand (Status R) in
*& ZMM_IS70953 eintragen, ohne Infosatzanlage (Altfaelle vor Jobstart).
*& Anlage mit ME_INFORECORD_MAINTAIN (Infosatz und PB00 samt Staffel in
*& einem Aufruf), COMMIT WORK AND WAIT je Material, danach Ruecklesen.
*& Tabelle ZMM_IS70953: STATUS R = Rueckstand (Pflege SM30),
*& STATUS K = Kein Preis schon gemeldet (schreibt der Report).
*& Ausserhalb P76 geht die Mail nur an die eigene SU01-Adresse.
*& 01.12.2026 T76/100, KOI (Agent sap-t76).
*& 02.12.2026 Toleranzen nach Fabio, P_KNKUN entfernt, S_RUECK neu.
*&---------------------------------------------------------------------*
REPORT z_mm_infosatz_70953 LINE-SIZE 250 NO STANDARD PAGE HEADING.

CONSTANTS:
  gc_lifnr TYPE lifnr   VALUE '0000070953',
  gc_ekorg TYPE ekorg   VALUE '1200',
  gc_werks TYPE werks_d VALUE '1200',
  gc_vkorg TYPE vkorg   VALUE '1100',
  gc_vtweg TYPE vtweg   VALUE '01',
  gc_kunnr TYPE kunnr   VALUE '0000000820',
  gc_pltyp TYPE pltyp   VALUE '14',
  gc_ekgrp TYPE bkgrp   VALUE '120',
  gc_aplfz TYPE plifz   VALUE 10,
  gc_bstae TYPE bstae   VALUE 'Z001',
  gc_ltsnr TYPE ltsnr   VALUE 'SPEZ',
  gc_st    TYPE meins   VALUE 'ST',
  gc_eur   TYPE waers   VALUE 'EUR',
  gc_chf   TYPE waers   VALUE 'CHF',
  gc_pb00  TYPE kschl   VALUE 'PB00',
  gc_z999  TYPE kschl   VALUE 'Z999',
  gc_z000  TYPE kschl   VALUE 'Z000',
  gc_datbi TYPE kodatbi VALUE '99991231'.

TYPES:
  BEGIN OF ty_stufe,
    kstbm TYPE konm-kstbm,
    quell TYPE konm-kbetr,
    eur   TYPE konm-kbetr,
  END OF ty_stufe,
  ty_stufen TYPE STANDARD TABLE OF ty_stufe WITH EMPTY KEY,
  BEGIN OF ty_mat,
    matnr    TYPE matnr,
    status   TYPE c LENGTH 12,
    grund    TYPE c LENGTH 120,
    neu      TYPE abap_bool,
    fall     TYPE c LENGTH 1,
    quelle   TYPE c LENGTH 16,
    knumh    TYPE knumh,
    konwa    TYPE waers,
    preis_q  TYPE konp-kbetr,
    preis    TYPE konp-kbetr,
    ltsnr    TYPE ltsnr,
    uebto    TYPE uebto,
    untto    TYPE untto,
    tol_knmt TYPE c LENGTH 1,          " ' ' keine, E eine, M mehrere
    tol_grund TYPE c LENGTH 120,
    stufen   TYPE ty_stufen,
    infnr    TYPE infnr,
  END OF ty_mat,
  BEGIN OF ty_hinweis,
    matnr TYPE matnr,
    text  TYPE c LENGTH 160,
  END OF ty_hinweis,
  ty_zeilen TYPE STANDARD TABLE OF string WITH EMPTY KEY,
  BEGIN OF ty_knmt,
    matnr TYPE matnr,
    untto TYPE untto,
    uebto TYPE uebto,
    uebtk TYPE uebtk,
  END OF ty_knmt.

DATA:
  gt_mat      TYPE STANDARD TABLE OF ty_mat WITH EMPTY KEY,
  gt_knmt     TYPE SORTED TABLE OF ty_knmt WITH NON-UNIQUE KEY matnr,
  gt_hinweis  TYPE STANDARD TABLE OF ty_hinweis WITH EMPTY KEY,
  gr_deink    TYPE RANGE OF mmsta,
  gr_sammel   TYPE RANGE OF matnr,
  gv_stichtag TYPE sy-datum,
  gv_kurs     TYPE tcurr-ukurs,
  gv_anlegen  TYPE i,
  gv_schutz   TYPE abap_bool,
  gv_mailinfo TYPE string,
  gv_matnr    TYPE matnr,
  gv_mail     TYPE ad_smtpadr.

PARAMETERS     p_test  AS CHECKBOX DEFAULT 'X'.
PARAMETERS     p_max   TYPE i DEFAULT 15.
SELECT-OPTIONS s_matnr FOR gv_matnr.
PARAMETERS     p_rueck AS CHECKBOX.
SELECT-OPTIONS s_mail  FOR gv_mail NO INTERVALS LOWER CASE.
SELECT-OPTIONS s_rueck FOR gv_matnr NO INTERVALS.

START-OF-SELECTION.
  gv_stichtag = sy-datum.
  IF s_rueck[] IS NOT INITIAL.
    PERFORM rueckstand_eintragen.
    RETURN.
  ENDIF.
  PERFORM knmt_lesen.
  PERFORM selektion.
  LOOP AT gt_mat ASSIGNING FIELD-SYMBOL(<gs_mat>) WHERE status = 'PRUEFEN'.
    PERFORM preis_ermitteln CHANGING <gs_mat>.
  ENDLOOP.
  PERFORM gedaechtnis_lesen.
  PERFORM anlage.
  PERFORM gedaechtnis_schreiben.
  PERFORM mail.
  PERFORM protokoll.

*&---------------------------------------------------------------------*
*& Kandidaten: MARC 1200 BESKZ F, ohne LVORM, MMSTA nicht DEINK B,
*& ohne jeden EINA-Satz 70953 (auch mit LOEKZ)
*&---------------------------------------------------------------------*
FORM selektion.
  DATA: lt_eina  TYPE SORTED TABLE OF matnr WITH NON-UNIQUE KEY table_line,
        lt_t141  TYPE STANDARD TABLE OF mmsta WITH EMPTY KEY,
        ls_mat   TYPE ty_mat.

  SELECT mmsta FROM t141 WHERE deink = 'B' INTO TABLE @lt_t141.
  LOOP AT lt_t141 INTO DATA(lv_mmsta).
    APPEND VALUE #( sign = 'I' option = 'EQ' low = lv_mmsta ) TO gr_deink.
  ENDLOOP.
  gr_sammel = VALUE #( sign = 'I' option = 'EQ'
                       ( low = 'B99999' ) ( low = 'D99999' )
                       ( low = 'E99999' ) ( low = 'K99999' ) ).

  SELECT matnr, mmsta FROM marc
    WHERE werks = @gc_werks AND beskz = 'F' AND lvorm = @space
      AND matnr IN @s_matnr
    INTO TABLE @DATA(lt_marc).
  IF lt_marc IS INITIAL.
    RETURN.
  ENDIF.

  SELECT matnr FROM eina FOR ALL ENTRIES IN @lt_marc
    WHERE matnr = @lt_marc-matnr AND lifnr = @gc_lifnr
    INTO TABLE @lt_eina.

  LOOP AT lt_marc INTO DATA(ls_marc).
    IF gr_deink IS NOT INITIAL AND ls_marc-mmsta IN gr_deink.
      CONTINUE.
    ENDIF.
    IF line_exists( lt_eina[ table_line = ls_marc-matnr ] ).
      CONTINUE.
    ENDIF.
    CLEAR ls_mat.
    ls_mat-matnr  = ls_marc-matnr.
    ls_mat-status = 'PRUEFEN'.
    PERFORM material_pruefen CHANGING ls_mat.
    APPEND ls_mat TO gt_mat.
  ENDLOOP.
  SORT gt_mat BY matnr.
ENDFORM.

*&---------------------------------------------------------------------*
*& Status je Material vor der Preisregel (Plan 2.3)
*&---------------------------------------------------------------------*
FORM material_pruefen CHANGING cs TYPE ty_mat.
  DATA lv_rc_mvke TYPE sysubrc.

  IF cs-matnr IN gr_sammel.
    cs-status = 'AUSGESCHL'.
    cs-grund  = 'Sammelmaterial'.
    RETURN.
  ENDIF.

  SELECT SINGLE knumh FROM a017
    WHERE kappl = 'M' AND kschl = @gc_pb00 AND lifnr = @gc_lifnr
      AND matnr = @cs-matnr AND ekorg = @gc_ekorg AND werks = @gc_werks
      AND esokz = '0'
    INTO @DATA(lv_knumh).
  IF sy-subrc = 0.
    cs-status = 'FEHLER'.
    cs-grund  = |PB00 { condense( |{ lv_knumh ALPHA = OUT }| ) } ohne Infosatz vorhanden (A017), nicht angelegt|.
    RETURN.
  ENDIF.

  SELECT SINGLE lvorm, mstae, mstav, meins FROM mara
    WHERE matnr = @cs-matnr INTO @DATA(ls_mara).
  SELECT SINGLE lvorm, vmsta FROM mvke
    WHERE matnr = @cs-matnr AND vkorg = @gc_vkorg AND vtweg = @gc_vtweg
    INTO @DATA(ls_mvke).
  lv_rc_mvke = sy-subrc.

  IF ls_mara-lvorm IS NOT INITIAL.
    cs-status = 'GESPERRT'.
    cs-grund  = 'MARA Loeschvormerkung'.
    RETURN.
  ENDIF.
  IF ls_mara-mstae IS NOT INITIAL AND gr_deink IS NOT INITIAL
     AND ls_mara-mstae IN gr_deink.
    cs-status = 'GESPERRT'.
    cs-grund  = |MARA-MSTAE { ls_mara-mstae }|.
    RETURN.
  ENDIF.
  IF lv_rc_mvke <> 0.
    cs-status = 'GESPERRT'.
    cs-grund  = 'Verkaufsdaten 1100/01 fehlen'.
    RETURN.
  ENDIF.
  IF ls_mvke-lvorm IS NOT INITIAL.
    cs-status = 'GESPERRT'.
    cs-grund  = 'MVKE 1100/01 Loeschvormerkung'.
    RETURN.
  ENDIF.

  SELECT SINGLE status FROM zmm_is70953
    WHERE matnr = @cs-matnr INTO @DATA(lv_status).
  IF sy-subrc = 0 AND lv_status = 'R' AND p_rueck IS INITIAL.
    cs-status = 'RUECKSTAND'.
    cs-grund  = 'Altbestand (ZMM_IS70953 Status R)'.
    RETURN.
  ENDIF.

  IF ls_mara-meins <> gc_st.
    cs-status = 'FEHLER'.
    cs-grund  = |Basismengeneinheit { ls_mara-meins } nicht ST|.
    RETURN.
  ENDIF.

  SELECT SINGLE @abap_true FROM mbew
    WHERE matnr = @cs-matnr AND bwkey = @gc_werks INTO @DATA(lv_mbew).
  IF sy-subrc <> 0.
    PERFORM hinweis USING cs-matnr 'Bewertung MBEW 1200 fehlt'.
  ENDIF.
  IF ls_mara-mstav IS NOT INITIAL.
    APPEND VALUE ty_hinweis( matnr = cs-matnr text = |MARA-MSTAV { ls_mara-mstav } gesetzt| ) TO gt_hinweis.
  ENDIF.
  IF ls_mvke-vmsta IS NOT INITIAL.
    APPEND VALUE ty_hinweis( matnr = cs-matnr text = |MVKE-VMSTA { ls_mvke-vmsta } gesetzt| ) TO gt_hinweis.
  ENDIF.
ENDFORM.

*&---------------------------------------------------------------------*
*& Preisregel (Plan 2.4): erste gueltige Stufe gewinnt, keine Ausweich-
*& stufe bei Plausifehler
*&---------------------------------------------------------------------*
FORM preis_ermitteln CHANGING cs TYPE ty_mat.
  DATA: lv_knumh TYPE knumh,
        lv_kschl TYPE kschl,
        lv_ok    TYPE abap_bool,
        ls_stufe TYPE ty_stufe.

  SELECT knumh, datab FROM a502
    WHERE kappl = 'V' AND kschl = @gc_z999 AND vkorg = @gc_vkorg
      AND kunnr = @gc_kunnr AND matnr = @cs-matnr
      AND datab <= @gv_stichtag AND datbi >= @gv_stichtag
    INTO TABLE @DATA(lt_k1).
  IF lt_k1 IS NOT INITIAL.
    SORT lt_k1 BY datab DESCENDING.
    lv_knumh  = lt_k1[ 1 ]-knumh.
    lv_kschl  = gc_z999.
    cs-fall   = 'B'.
    cs-quelle = 'Z999 Kunde 820'.
  ELSE.
    SELECT knumh, datab FROM a503
      WHERE kappl = 'V' AND kschl = @gc_z999 AND vkorg = @gc_vkorg
        AND pltyp = @gc_pltyp AND matnr = @cs-matnr
        AND datab <= @gv_stichtag AND datbi >= @gv_stichtag
      INTO TABLE @DATA(lt_k2).
    IF lt_k2 IS NOT INITIAL.
      SORT lt_k2 BY datab DESCENDING.
      lv_knumh  = lt_k2[ 1 ]-knumh.
      lv_kschl  = gc_z999.
      cs-fall   = 'B'.
      cs-quelle = 'Z999 PL 14'.
    ELSE.
      SELECT knumh, datab FROM a504
        WHERE kappl = 'V' AND kschl = @gc_z000 AND vkorg = @gc_vkorg
          AND matnr = @cs-matnr
          AND datab <= @gv_stichtag AND datbi >= @gv_stichtag
        INTO TABLE @DATA(lt_k3).
      IF lt_k3 IS NOT INITIAL.
        SORT lt_k3 BY datab DESCENDING.
        lv_knumh  = lt_k3[ 1 ]-knumh.
        lv_kschl  = gc_z000.
        cs-fall   = 'A'.
        cs-quelle = 'Z000'.
      ELSE.
        cs-status = 'KEIN_PREIS'.
        cs-grund  = 'keine gueltige Z999 (Kunde 820, PL 14) und keine Z000 in VKORG 1100'.
        RETURN.
      ENDIF.
    ENDIF.
  ENDIF.
  cs-knumh = lv_knumh.
  IF cs-fall = 'B'.
    cs-ltsnr = gc_ltsnr.
  ELSE.
    CLEAR cs-ltsnr.
  ENDIF.

  SELECT kopos, kbetr, konwa, kpein, kmein, krech, kzbzg, konms, loevm_ko
    FROM konp
    WHERE knumh = @lv_knumh AND kschl = @lv_kschl
    INTO TABLE @DATA(lt_konp).
  IF lt_konp IS INITIAL.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Konditionsposition fehlt (KONP { condense( |{ lv_knumh ALPHA = OUT }| ) })|.
    RETURN.
  ENDIF.
  SORT lt_konp BY kopos.
  DATA(ls_konp) = lt_konp[ 1 ].
  cs-konwa   = ls_konp-konwa.
  cs-preis_q = ls_konp-kbetr.

  IF ls_konp-loevm_ko IS NOT INITIAL.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Kondition mit Loeschvormerkung|.
    RETURN.
  ENDIF.
  IF ls_konp-kmein <> gc_st.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Konditionsmengeneinheit { ls_konp-kmein } nicht ST|.
    RETURN.
  ENDIF.
  IF ls_konp-kpein <> 1.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Preiseinheit { ls_konp-kpein } nicht 1|.
    RETURN.
  ENDIF.
  IF ls_konp-krech <> 'C'.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Rechenregel { ls_konp-krech } nicht C (Menge)|.
    RETURN.
  ENDIF.
  IF ls_konp-konwa <> gc_chf AND ls_konp-konwa <> gc_eur.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Waehrung { ls_konp-konwa } nicht CHF oder EUR|.
    RETURN.
  ENDIF.
  IF ls_konp-kbetr <= 0.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = |{ cs-quelle }: Betrag { ls_konp-kbetr } { ls_konp-konwa } nicht groesser 0|.
    RETURN.
  ENDIF.

  IF cs-fall = 'B'.
    SELECT klfn1, kstbm, kbetr FROM konm
      WHERE knumh = @lv_knumh AND kopos = @ls_konp-kopos
      INTO TABLE @DATA(lt_konm).
    IF lt_konm IS NOT INITIAL.
      SORT lt_konm BY klfn1.
      IF ls_konp-kzbzg <> 'C' OR ls_konp-konms <> gc_st.
        cs-status = 'KEIN_PREIS'.
        cs-grund  = |{ cs-quelle }: Staffel nicht als Mengenstaffel in ST (KZBZG { ls_konp-kzbzg }, KONMS { ls_konp-konms })|.
        RETURN.
      ENDIF.
      IF lt_konm[ 1 ]-kstbm <> 1.
        cs-status = 'KEIN_PREIS'.
        cs-grund  = |{ cs-quelle }: Staffel beginnt nicht bei 1 ST|.
        RETURN.
      ENDIF.
      LOOP AT lt_konm INTO DATA(ls_konm).
        IF ls_konm-kbetr <= 0.
          cs-status = 'KEIN_PREIS'.
          cs-grund  = |{ cs-quelle }: Staffelbetrag nicht groesser 0|.
          RETURN.
        ENDIF.
        CLEAR ls_stufe.
        ls_stufe-kstbm = ls_konm-kstbm.
        ls_stufe-quell = ls_konm-kbetr.
        APPEND ls_stufe TO cs-stufen.
      ENDLOOP.
      cs-preis_q = lt_konm[ 1 ]-kbetr.
      IF ls_konp-kbetr <> lt_konm[ 1 ]-kbetr.
        APPEND VALUE ty_hinweis( matnr = cs-matnr
          text = |KONP-KBETR { ls_konp-kbetr } weicht von erster Staffelstufe { lt_konm[ 1 ]-kbetr } ab, Staffel genommen| )
          TO gt_hinweis.
      ENDIF.
    ENDIF.
  ENDIF.

  IF cs-konwa = gc_chf.
    PERFORM chf_nach_eur USING cs-preis_q CHANGING cs-preis lv_ok.
    IF lv_ok = abap_false.
      cs-status = 'KEIN_PREIS'.
      cs-grund  = 'kein Kurs P EUR/CHF zum Stichtag'.
      RETURN.
    ENDIF.
    LOOP AT cs-stufen ASSIGNING FIELD-SYMBOL(<ls_st>).
      PERFORM chf_nach_eur USING <ls_st>-quell CHANGING <ls_st>-eur lv_ok.
    ENDLOOP.
  ELSE.
    cs-preis = cs-preis_q.
    LOOP AT cs-stufen ASSIGNING <ls_st>.
      <ls_st>-eur = <ls_st>-quell.
    ENDLOOP.
  ENDIF.
  IF cs-preis <= 0.
    cs-status = 'KEIN_PREIS'.
    cs-grund  = 'Preis in EUR nach Umrechnung nicht groesser 0'.
    RETURN.
  ENDIF.

  PERFORM toleranz_ermitteln CHANGING cs.

  cs-status = 'ANLEGEN'.
ENDFORM.

*&---------------------------------------------------------------------*
*& KNMT VKORG 1100 einmal lesen: alle Vertriebswege, alle Kunden, nur
*& Eintraege mit Toleranz oder unbegrenzter Ueberlieferung (Fabio 02.12.)
*&---------------------------------------------------------------------*
FORM knmt_lesen.
  SELECT DISTINCT matnr, untto, uebto, uebtk FROM knmt
    WHERE vkorg = @gc_vkorg
      AND ( untto <> 0 OR uebto <> 0 OR uebtk <> @space )
    INTO CORRESPONDING FIELDS OF TABLE @gt_knmt.
ENDFORM.

*&---------------------------------------------------------------------*
*& Toleranz je Material: 0/0 zaehlt nicht; genau eine -> uebernehmen;
*& mehrere verschiedene -> 0/0 und melden; keine -> 0/0.
*& UEBTK (unbegrenzt) nie uebernehmen, nur als Hinweis.
*&---------------------------------------------------------------------*
FORM toleranz_ermitteln CHANGING cs TYPE ty_mat.
  TYPES: BEGIN OF ty_tol,
           untto TYPE untto,
           uebto TYPE uebto,
         END OF ty_tol.
  DATA: lt_tol   TYPE SORTED TABLE OF ty_tol WITH UNIQUE KEY untto uebto,
        lv_uebtk TYPE i,
        lv_txt   TYPE string.

  cs-untto = 0.
  cs-uebto = 0.
  CLEAR: cs-tol_knmt, cs-tol_grund.

  LOOP AT gt_knmt INTO DATA(ls_k) WHERE matnr = cs-matnr.
    IF ls_k-uebtk IS NOT INITIAL.
      lv_uebtk = lv_uebtk + 1.
    ENDIF.
    IF ls_k-untto = 0 AND ls_k-uebto = 0.
      CONTINUE.
    ENDIF.
    INSERT VALUE ty_tol( untto = ls_k-untto uebto = ls_k-uebto ) INTO TABLE lt_tol.
  ENDLOOP.

  IF lv_uebtk > 0.
    PERFORM hinweis USING cs-matnr
      'KNMT 1100: unbegrenzte Ueberlieferung gepflegt, nicht uebernommen'.
  ENDIF.

  IF lines( lt_tol ) = 1.
    cs-untto    = lt_tol[ 1 ]-untto.
    cs-uebto    = lt_tol[ 1 ]-uebto.
    cs-tol_knmt = 'E'.
  ELSEIF lines( lt_tol ) > 1.
    cs-tol_knmt = 'M'.
    LOOP AT lt_tol INTO DATA(ls_t).
      IF lv_txt IS NOT INITIAL.
        lv_txt = |{ lv_txt }, |.
      ENDIF.
      lv_txt = |{ lv_txt }{ ls_t-untto }/{ ls_t-uebto }|.
    ENDLOOP.
    cs-tol_grund = |mehrere Toleranzen in KNMT 1100 (unter/ueber): { lv_txt }, 0/0 gesetzt|.
  ENDIF.
ENDFORM.

*&---------------------------------------------------------------------*
*& CHF -> EUR mit Kurstyp P zum Stichtag (TCURR fuehrt nur EUR -> CHF)
*&---------------------------------------------------------------------*
FORM chf_nach_eur USING    iv_chf TYPE konp-kbetr
                  CHANGING cv_eur TYPE konp-kbetr
                           cv_ok  TYPE abap_bool.
  DATA: lv_eur  TYPE p LENGTH 15 DECIMALS 2,
        lv_kurs TYPE tcurr-ukurs.

  cv_ok = abap_false.
  CALL FUNCTION 'CONVERT_TO_FOREIGN_CURRENCY'
    EXPORTING
      date             = gv_stichtag
      foreign_currency = gc_eur
      local_amount     = iv_chf
      local_currency   = gc_chf
      type_of_rate     = 'P'
    IMPORTING
      exchange_rate    = lv_kurs
      foreign_amount   = lv_eur
    EXCEPTIONS
      OTHERS           = 1.
  IF sy-subrc = 0.
    cv_eur  = lv_eur.
    cv_ok   = abap_true.
    gv_kurs = lv_kurs.
  ENDIF.
ENDFORM.

*&---------------------------------------------------------------------*
*& Kein Preis neu? (noch keine K-Zeile in ZMM_IS70953)
*&---------------------------------------------------------------------*
FORM gedaechtnis_lesen.
  SELECT matnr, status FROM zmm_is70953 INTO TABLE @DATA(lt_g).
  SORT lt_g BY matnr.
  LOOP AT gt_mat ASSIGNING FIELD-SYMBOL(<ls>) WHERE status = 'KEIN_PREIS'.
    READ TABLE lt_g INTO DATA(ls_g) WITH KEY matnr = <ls>-matnr BINARY SEARCH.
    IF sy-subrc = 0 AND ls_g-status = 'K'.
      <ls>-neu = abap_false.
    ELSE.
      <ls>-neu = abap_true.
    ENDIF.
  ENDLOOP.
ENDFORM.

*&---------------------------------------------------------------------*
*& Schutz (Plan 2.7) und Anlage
*&---------------------------------------------------------------------*
FORM anlage.
  CLEAR gv_anlegen.
  LOOP AT gt_mat TRANSPORTING NO FIELDS WHERE status = 'ANLEGEN'.
    gv_anlegen = gv_anlegen + 1.
  ENDLOOP.
  IF gv_anlegen > p_max.
    gv_schutz = abap_true.
    IF p_test IS INITIAL.
      LOOP AT gt_mat ASSIGNING FIELD-SYMBOL(<ls>) WHERE status = 'ANLEGEN'.
        <ls>-status = 'SCHUTZ'.
        <ls>-grund  = |nicht angelegt: { gv_anlegen } Anlagen sind mehr als das Maximum { p_max }|.
      ENDLOOP.
      RETURN.
    ENDIF.
  ENDIF.
  LOOP AT gt_mat ASSIGNING <ls> WHERE status = 'ANLEGEN'.
    PERFORM infosatz_anlegen CHANGING <ls>.
  ENDLOOP.
ENDFORM.

*&---------------------------------------------------------------------*
*& Ein Material: ME_INFORECORD_MAINTAIN (Plan 2.5)
*&---------------------------------------------------------------------*
FORM infosatz_anlegen CHANGING cs TYPE ty_mat.
  DATA: ls_eina   TYPE mewieina,
        ls_einax  TYPE mewieinax,
        ls_eine   TYPE mewieine,
        ls_einex  TYPE mewieinex,
        ls_eina_e TYPE mewieina,
        ls_eine_e TYPE mewieine,
        lt_valid  TYPE STANDARD TABLE OF mewivalidity,
        lt_cond   TYPE STANDARD TABLE OF mewicondition,
        lt_scq    TYPE STANDARD TABLE OF mewiscalequan,
        lt_scv    TYPE STANDARD TABLE OF mewiscaleval,
        lt_txt    TYPE mewipirtext_t,
        lt_ret    TYPE mewi_t_return,
        ls_valid  TYPE mewivalidity,
        ls_cond   TYPE mewicondition,
        ls_scq    TYPE mewiscalequan,
        lv_unit   TYPE c LENGTH 3,
        lv_line   TYPE klfn1,
        lv_fehler TYPE c LENGTH 120,
        lv_rc     TYPE sysubrc.

  CALL FUNCTION 'CONVERSION_EXIT_CUNIT_OUTPUT'
    EXPORTING
      input    = gc_st
      language = sy-langu
    IMPORTING
      output   = lv_unit
    EXCEPTIONS
      OTHERS   = 1.
  IF sy-subrc <> 0 OR lv_unit IS INITIAL.
    lv_unit = gc_st.
  ENDIF.

  ls_eina-material   = cs-matnr.   ls_einax-material   = abap_true.
  ls_eina-vendor     = gc_lifnr.   ls_einax-vendor     = abap_true.
  ls_eina-po_unit    = gc_st.      ls_einax-po_unit    = abap_true.
  ls_eina-conv_num1  = 1.          ls_einax-conv_num1  = abap_true.
  ls_eina-conv_den1  = 1.          ls_einax-conv_den1  = abap_true.
  ls_eina-vend_part  = cs-ltsnr.   ls_einax-vend_part  = abap_true.

  ls_eine-purch_org  = gc_ekorg.   ls_einex-purch_org  = abap_true.
  ls_eine-info_type  = '0'.        ls_einex-info_type  = abap_true.
  ls_eine-plant      = gc_werks.   ls_einex-plant      = abap_true.
  ls_eine-pur_group  = gc_ekgrp.   ls_einex-pur_group  = abap_true.
  ls_eine-plnd_delry = gc_aplfz.   ls_einex-plnd_delry = abap_true.
  ls_eine-nrm_po_qty = 1.          ls_einex-nrm_po_qty = abap_true.
  ls_eine-overdeltol = cs-uebto.   ls_einex-overdeltol = abap_true.
  ls_eine-under_tol  = cs-untto.   ls_einex-under_tol  = abap_true.
* Unbegrenzte Ueberlieferung nie setzen (Fabio 02.12.): leer mit X-Kennz.
  CLEAR ls_eine-unlimited.         ls_einex-unlimited  = abap_true.
  ls_eine-conf_ctrl  = gc_bstae.   ls_einex-conf_ctrl  = abap_true.
  ls_eine-price_unit = 1.          ls_einex-price_unit = abap_true.
  ls_eine-orderpr_un = gc_st.      ls_einex-orderpr_un = abap_true.
  ls_eine-currency   = gc_eur.     ls_einex-currency   = abap_true.
  CLEAR ls_eine-period_ind_expiration_date.
  ls_einex-period_ind_expiration_date = abap_true.
  CLEAR ls_eine-tax_code.          ls_einex-tax_code   = abap_true.
  CLEAR ls_eine-gr_basediv.        ls_einex-gr_basediv = abap_true.
  CLEAR ls_eine-incoterms1.        ls_einex-incoterms1 = abap_true.
* NET_PRICE bewusst nicht setzen: mit Konditionen bricht der Baustein
* sonst mit 00 001 ab; NETPR kommt aus der PB00.

  ls_valid-serial_id  = '01'.
  ls_valid-plant      = gc_werks.
  ls_valid-valid_from = gv_stichtag.
  ls_valid-valid_to   = gc_datbi.
  APPEND ls_valid TO lt_valid.

  ls_cond-serial_id   = '01'.
  ls_cond-cond_count  = '01'.
  ls_cond-cond_type   = gc_pb00.
  ls_cond-cond_value  = cs-preis.
  ls_cond-currency    = gc_eur.
  ls_cond-cond_p_unt  = 1.
  ls_cond-cond_unit   = lv_unit.
  ls_cond-base_uom    = lv_unit.
  ls_cond-numerator   = 1.
  ls_cond-denominator = 1.
  ls_cond-calctypcon  = 'C'.
  ls_cond-scale_type  = 'A'.
  IF cs-stufen IS NOT INITIAL.
    ls_cond-scale_base_ty = 'C'.
    ls_cond-scale_unit    = lv_unit.
    LOOP AT cs-stufen INTO DATA(ls_st).
      lv_line = lv_line + 1.
      CLEAR ls_scq.
      ls_scq-serial_no      = '01'.
      ls_scq-cond_count     = '01'.
      ls_scq-line_no        = lv_line.
      ls_scq-scale_base_qty = ls_st-kstbm.
      ls_scq-cond_value     = ls_st-eur.
      APPEND ls_scq TO lt_scq.
    ENDLOOP.
  ENDIF.
  APPEND ls_cond TO lt_cond.

  TRY.
      CALL FUNCTION 'ME_INFORECORD_MAINTAIN'
        EXPORTING
          i_eina           = ls_eina
          i_einax          = ls_einax
          i_eine           = ls_eine
          i_einex          = ls_einex
          testrun          = p_test
        IMPORTING
          e_eina           = ls_eina_e
          e_eine           = ls_eine_e
        TABLES
          txt_lines        = lt_txt
          cond_validity    = lt_valid
          condition        = lt_cond
          cond_scale_value = lt_scv
          cond_scale_quan  = lt_scq
          return           = lt_ret
        EXCEPTIONS
          error_message    = 1
          OTHERS           = 2.
      lv_rc = sy-subrc.
      IF lv_rc <> 0.
        MESSAGE ID sy-msgid TYPE 'S' NUMBER sy-msgno
          WITH sy-msgv1 sy-msgv2 sy-msgv3 sy-msgv4 INTO lv_fehler.
      ENDIF.
    CATCH cx_root INTO DATA(lx_fehler).
      lv_rc = 9.
      lv_fehler = lx_fehler->get_text( ).
  ENDTRY.

  LOOP AT lt_ret INTO DATA(ls_ret).
    IF ls_ret-type = 'E' OR ls_ret-type = 'A' OR ls_ret-type = 'X'.
      IF lv_fehler IS INITIAL.
        lv_fehler = |{ ls_ret-code } { ls_ret-message }|.
      ENDIF.
      IF lv_rc = 0.
        lv_rc = 4.
      ENDIF.
    ELSEIF ls_ret-type = 'W' AND ls_ret-code <> 'ME092' AND ls_ret-code <> '06340'.
* ME092 (vorwiegend intern beschafft) und 06340 (Mengeneinheiten pruefen)
* kommen in T76 bei jedem Material; nicht melden
      APPEND VALUE ty_hinweis( matnr = cs-matnr text = |Warnung { ls_ret-code } { ls_ret-message }| ) TO gt_hinweis.
    ENDIF.
  ENDLOOP.

  IF p_test = abap_true.
    ROLLBACK WORK.
    IF lv_rc = 0.
      cs-status = 'TEST_OK'.
      cs-grund  = 'Simulation ohne Fehler'.
    ELSE.
      cs-status = 'FEHLER'.
      cs-grund  = |Simulation: { lv_fehler }|.
    ENDIF.
    RETURN.
  ENDIF.

  IF lv_rc <> 0.
    ROLLBACK WORK.
    cs-status = 'FEHLER'.
    cs-grund  = lv_fehler.
    RETURN.
  ENDIF.

  COMMIT WORK AND WAIT.
  cs-infnr  = ls_eina_e-info_rec.
  cs-status = 'ANGELEGT'.
  PERFORM ruecklesen CHANGING cs.
ENDFORM.

*&---------------------------------------------------------------------*
*& Ruecklesen nach dem Commit (Plan 2.6)
*&---------------------------------------------------------------------*
FORM ruecklesen CHANGING cs TYPE ty_mat.
  DATA: lt_abw TYPE STANDARD TABLE OF string WITH EMPTY KEY,
        lv_i   TYPE i.

  SELECT SINGLE infnr, meins, umrez, umren, ltsnr, loekz FROM eina
    WHERE matnr = @cs-matnr AND lifnr = @gc_lifnr INTO @DATA(ls_eina).
  IF sy-subrc <> 0.
    cs-status = 'FEHLER'.
    cs-grund  = 'Anlage gemeldet, aber EINA fehlt (Verbuchung pruefen, SM13)'.
    RETURN.
  ENDIF.
  cs-infnr = ls_eina-infnr.
  IF ls_eina-meins <> gc_st OR ls_eina-umrez <> 1 OR ls_eina-umren <> 1.
    APPEND 'EINA Einheit' TO lt_abw.
  ENDIF.
  IF ls_eina-ltsnr <> cs-ltsnr.
    APPEND 'EINA-LTSNR' TO lt_abw.
  ENDIF.
  IF ls_eina-loekz IS NOT INITIAL.
    APPEND 'EINA-LOEKZ' TO lt_abw.
  ENDIF.

  SELECT SINGLE ekgrp, waers, aplfz, norbm, uebto, untto, uebtk, bstae, netpr,
                peinh, bprme, mwskz, webre, inco1, iprkz, loekz
    FROM eine
    WHERE infnr = @ls_eina-infnr AND ekorg = @gc_ekorg AND esokz = '0'
      AND werks = @gc_werks
    INTO @DATA(ls_eine).
  IF sy-subrc <> 0.
    APPEND 'EINE fehlt' TO lt_abw.
  ELSE.
    IF ls_eine-ekgrp <> gc_ekgrp.  APPEND 'EINE-EKGRP' TO lt_abw. ENDIF.
    IF ls_eine-waers <> gc_eur.    APPEND 'EINE-WAERS' TO lt_abw. ENDIF.
    IF ls_eine-aplfz <> gc_aplfz.  APPEND 'EINE-APLFZ' TO lt_abw. ENDIF.
    IF ls_eine-norbm <> 1.         APPEND 'EINE-NORBM' TO lt_abw. ENDIF.
    IF ls_eine-uebto <> cs-uebto.  APPEND 'EINE-UEBTO' TO lt_abw. ENDIF.
    IF ls_eine-untto <> cs-untto.  APPEND 'EINE-UNTTO' TO lt_abw. ENDIF.
    IF ls_eine-uebtk IS NOT INITIAL. APPEND 'EINE-UEBTK' TO lt_abw. ENDIF.
    IF ls_eine-bstae <> gc_bstae.  APPEND 'EINE-BSTAE' TO lt_abw. ENDIF.
    IF ls_eine-netpr <> cs-preis.  APPEND 'EINE-NETPR' TO lt_abw. ENDIF.
    IF ls_eine-peinh <> 1.         APPEND 'EINE-PEINH' TO lt_abw. ENDIF.
    IF ls_eine-bprme <> gc_st.     APPEND 'EINE-BPRME' TO lt_abw. ENDIF.
    IF ls_eine-mwskz IS NOT INITIAL OR ls_eine-webre IS NOT INITIAL
       OR ls_eine-inco1 IS NOT INITIAL OR ls_eine-iprkz IS NOT INITIAL.
      APPEND 'EINE MWSKZ/WEBRE/INCO1/IPRKZ' TO lt_abw.
    ENDIF.
    IF ls_eine-loekz IS NOT INITIAL. APPEND 'EINE-LOEKZ' TO lt_abw. ENDIF.
  ENDIF.

  SELECT knumh, datab, datbi FROM a017
    WHERE kappl = 'M' AND kschl = @gc_pb00 AND lifnr = @gc_lifnr
      AND matnr = @cs-matnr AND ekorg = @gc_ekorg AND werks = @gc_werks
      AND esokz = '0' AND datab <= @gv_stichtag AND datbi >= @gv_stichtag
    INTO TABLE @DATA(lt_a017).
  lv_i = lines( lt_a017 ).
  IF lv_i <> 1.
    APPEND |A017 gueltig { lv_i } statt 1| TO lt_abw.
  ELSE.
    DATA(ls_a017) = lt_a017[ 1 ].
    IF ls_a017-datab <> gv_stichtag OR ls_a017-datbi <> gc_datbi.
      APPEND 'A017 Gueltigkeit' TO lt_abw.
    ENDIF.
    SELECT SINGLE kbetr, konwa, kpein, kmein FROM konp
      WHERE knumh = @ls_a017-knumh AND kopos = '01' INTO @DATA(ls_konp).
    IF sy-subrc <> 0 OR ls_konp-kbetr <> cs-preis OR ls_konp-konwa <> gc_eur
       OR ls_konp-kpein <> 1 OR ls_konp-kmein <> gc_st.
      APPEND 'KONP' TO lt_abw.
    ENDIF.
    SELECT klfn1, kstbm, kbetr FROM konm
      WHERE knumh = @ls_a017-knumh AND kopos = '01'
      INTO TABLE @DATA(lt_konm).
    SORT lt_konm BY klfn1.
    IF lines( lt_konm ) <> lines( cs-stufen ).
      APPEND 'KONM Anzahl Stufen' TO lt_abw.
    ELSE.
      LOOP AT lt_konm INTO DATA(ls_konm).
        lv_i = sy-tabix.
        READ TABLE cs-stufen INTO DATA(ls_st) INDEX lv_i.
        IF ls_konm-kstbm <> ls_st-kstbm OR ls_konm-kbetr <> ls_st-eur.
          APPEND |KONM Stufe { lv_i }| TO lt_abw.
        ENDIF.
      ENDLOOP.
    ENDIF.
  ENDIF.

  IF lt_abw IS NOT INITIAL.
    cs-status = 'FEHLER'.
    cs-grund  = |angelegt { cs-infnr }, Ruecklesen abweichend: { concat_lines_of( table = lt_abw sep = ', ' ) }|.
  ENDIF.
ENDFORM.

*&---------------------------------------------------------------------*
*& Gedaechtnis schreiben (nur echter Lauf, Plan 2.8)
*&---------------------------------------------------------------------*
FORM gedaechtnis_schreiben.
  DATA ls_z TYPE zmm_is70953.

  IF p_test = abap_true.
    RETURN.
  ENDIF.
  SELECT matnr, status FROM zmm_is70953 INTO TABLE @DATA(lt_g).
  SORT lt_g BY matnr.
  LOOP AT gt_mat INTO DATA(ls_mat).
    READ TABLE lt_g INTO DATA(ls_g) WITH KEY matnr = ls_mat-matnr BINARY SEARCH.
    IF sy-subrc = 0.
      IF ls_mat-status = 'ANGELEGT' AND ls_g-status = 'K'.
        DELETE FROM zmm_is70953 WHERE matnr = @ls_mat-matnr AND status = 'K'.
      ELSE.
        UPDATE zmm_is70953 SET aedat = @sy-datum WHERE matnr = @ls_mat-matnr.
      ENDIF.
    ELSEIF ls_mat-status = 'KEIN_PREIS'.
      CLEAR ls_z.
      ls_z-matnr  = ls_mat-matnr.
      ls_z-status = 'K'.
      ls_z-erdat  = sy-datum.
      ls_z-aedat  = sy-datum.
      ls_z-bemerk = ls_mat-grund.
      INSERT zmm_is70953 FROM @ls_z.
    ENDIF.
  ENDLOOP.
  COMMIT WORK.
ENDFORM.

*&---------------------------------------------------------------------*
*& Altfaelle als Rueckstand eintragen (S_RUECK, nur Dialog, Fabio 02.12.)
*& Nur Einzelwerte; Material muss in MARA stehen. Neu -> R, K -> R,
*& R bleibt. Keine Infosatzanlage in diesem Lauf. P_TEST: nur anzeigen.
*&---------------------------------------------------------------------*
FORM rueckstand_eintragen.
  DATA: lt_mat   TYPE SORTED TABLE OF matnr WITH UNIQUE KEY table_line,
        lt_text  TYPE ty_zeilen,
        ls_z     TYPE zmm_is70953,
        lv_matnr TYPE matnr,
        lv_m     TYPE string,
        lv_txt   TYPE string,
        lv_datum TYPE c LENGTH 10,
        lv_bem   TYPE zmm_is70953-bemerk,
        lv_rc    TYPE sysubrc,
        lv_neu   TYPE i,
        lv_k_r   TYPE i,
        lv_schon TYPE i,
        lv_unbek TYPE i.

  IF sy-batch = abap_true.
    lv_txt = 'S_RUECK nur im Dialog, nichts eingetragen'.
    WRITE / lv_txt.
    RETURN.
  ENDIF.
  LOOP AT s_rueck INTO DATA(ls_r).
    IF ls_r-sign <> 'I' OR ls_r-option <> 'EQ'.
      lv_txt = |S_RUECK: nur Einzelwerte erlaubt ({ ls_r-sign } { ls_r-option } { ls_r-low }), nichts eingetragen|.
      WRITE / lv_txt.
      RETURN.
    ENDIF.
    CALL FUNCTION 'CONVERSION_EXIT_MATN1_INPUT'
      EXPORTING
        input  = ls_r-low
      IMPORTING
        output = lv_matnr
      EXCEPTIONS
        OTHERS = 1.
    IF sy-subrc <> 0.
      lv_matnr = ls_r-low.
    ENDIF.
    INSERT lv_matnr INTO TABLE lt_mat.
  ENDLOOP.

  SELECT matnr, status FROM zmm_is70953 INTO TABLE @DATA(lt_g).
  SORT lt_g BY matnr.
  DATA ls_g LIKE LINE OF lt_g.
  WRITE sy-datum TO lv_datum DD/MM/YYYY.
  lv_bem = |Rueckstand (S_RUECK) { lv_datum }|.

  LOOP AT lt_mat INTO lv_matnr.
    lv_m = condense( |{ lv_matnr ALPHA = OUT }| ).
    SELECT SINGLE @abap_true FROM mara WHERE matnr = @lv_matnr INTO @DATA(lv_da).
    IF sy-subrc <> 0.
      lv_unbek = lv_unbek + 1.
      APPEND |{ lv_m WIDTH = 19 }unbekannt (MARA), nicht eingetragen| TO lt_text.
      CONTINUE.
    ENDIF.
    CLEAR ls_g.
    READ TABLE lt_g INTO ls_g WITH KEY matnr = lv_matnr BINARY SEARCH.
    lv_rc = sy-subrc.
    IF lv_rc = 0 AND ls_g-status = 'R'.
      lv_schon = lv_schon + 1.
      APPEND |{ lv_m WIDTH = 19 }schon R| TO lt_text.
    ELSEIF lv_rc = 0.
      lv_k_r = lv_k_r + 1.
      APPEND |{ lv_m WIDTH = 19 }{ ls_g-status } -> R| TO lt_text.
      IF p_test IS INITIAL.
        UPDATE zmm_is70953 SET status = 'R', aedat = @sy-datum, bemerk = @lv_bem
          WHERE matnr = @lv_matnr.
      ENDIF.
    ELSE.
      lv_neu = lv_neu + 1.
      APPEND |{ lv_m WIDTH = 19 }neu R| TO lt_text.
      IF p_test IS INITIAL.
        CLEAR ls_z.
        ls_z-matnr  = lv_matnr.
        ls_z-status = 'R'.
        ls_z-erdat  = sy-datum.
        ls_z-aedat  = sy-datum.
        ls_z-bemerk = lv_bem.
        INSERT zmm_is70953 FROM @ls_z.
      ENDIF.
    ENDIF.
  ENDLOOP.
  IF p_test IS INITIAL.
    COMMIT WORK.
    lv_txt = |RUECKSTAND EINGETRAGEN (ZMM_IS70953), System { sy-sysid }/{ sy-mandt }|.
  ELSE.
    lv_txt = |TESTLAUF RUECKSTAND: nichts eingetragen, System { sy-sysid }/{ sy-mandt }|.
  ENDIF.
  WRITE / lv_txt.
  lv_txt = |Materialien { lines( lt_mat ) }: neu R { lv_neu }, K -> R { lv_k_r }, schon R { lv_schon }, unbekannt { lv_unbek }|.
  WRITE / lv_txt.
  SKIP.
  LOOP AT lt_text INTO lv_txt.
    WRITE / lv_txt.
  ENDLOOP.
ENDFORM.

*&---------------------------------------------------------------------*
FORM hinweis USING iv_matnr TYPE matnr
                   iv_text  TYPE csequence.
  DATA ls_h TYPE ty_hinweis.
  ls_h-matnr = iv_matnr.
  ls_h-text  = iv_text.
  APPEND ls_h TO gt_hinweis.
ENDFORM.

*&---------------------------------------------------------------------*
*& Text fuer Liste und Mail (iv_mail = X: bekannte Kein-Preis-Faelle
*& nur als Zahl)
*&---------------------------------------------------------------------*
FORM text_aufbauen USING iv_mail TYPE abap_bool
                   CHANGING ct TYPE ty_zeilen.
  DATA: lv_kand     TYPE i,
        lv_angelegt TYPE i,
        lv_testok   TYPE i,
        lv_kein     TYPE i,
        lv_kein_neu TYPE i,
        lv_fehler   TYPE i,
        lv_gesperrt TYPE i,
        lv_rueck    TYPE i,
        lv_ausg     TYPE i,
        lv_schutz   TYPE i,
        lv_m        TYPE string,
        lv_tol      TYPE string,
        lv_staffel  TYPE string,
        lv_datum    TYPE c LENGTH 10,
        lv_zeit     TYPE c LENGTH 8.

  CLEAR ct.
  LOOP AT gt_mat INTO DATA(ls_mat).
    lv_kand = lv_kand + 1.
    CASE ls_mat-status.
      WHEN 'ANGELEGT'.   lv_angelegt = lv_angelegt + 1.
      WHEN 'TEST_OK'.    lv_testok   = lv_testok + 1.
      WHEN 'KEIN_PREIS'.
        lv_kein = lv_kein + 1.
        IF ls_mat-neu = abap_true.
          lv_kein_neu = lv_kein_neu + 1.
        ENDIF.
      WHEN 'FEHLER'.     lv_fehler   = lv_fehler + 1.
      WHEN 'GESPERRT'.   lv_gesperrt = lv_gesperrt + 1.
      WHEN 'RUECKSTAND'. lv_rueck    = lv_rueck + 1.
      WHEN 'AUSGESCHL'.  lv_ausg     = lv_ausg + 1.
      WHEN 'SCHUTZ'.     lv_schutz   = lv_schutz + 1.
    ENDCASE.
  ENDLOOP.

  WRITE sy-datum TO lv_datum DD/MM/YYYY.
  WRITE sy-uzeit TO lv_zeit USING EDIT MASK '__:__:__'.
  APPEND |Infosatz 70953 / EKORG 1200 / Werk 1200 (Z_MM_INFOSATZ_70953)| TO ct.
  APPEND |Lauf { lv_datum } { lv_zeit }, System { sy-sysid }/{ sy-mandt }, Benutzer { sy-uname }| TO ct.
  IF p_test = abap_true.
    APPEND 'TESTLAUF: nichts angelegt (ME_INFORECORD_MAINTAIN mit TESTRUN)' TO ct.
  ENDIF.
  IF gv_schutz = abap_true.
    IF p_test = abap_true.
      APPEND |SCHUTZ wuerde greifen: { gv_anlegen } Anlagen sind mehr als das Maximum { p_max }| TO ct.
    ELSE.
      APPEND |SCHUTZ: { gv_anlegen } Anlagen sind mehr als das Maximum { p_max }, nichts angelegt| TO ct.
    ENDIF.
  ENDIF.
  APPEND |Kandidaten { lv_kand }: angelegt { lv_angelegt }, Testlauf ok { lv_testok }, | &&
         |kein Preis { lv_kein } (neu { lv_kein_neu }), Fehler { lv_fehler }, gesperrt { lv_gesperrt }, | &&
         |Rueckstand { lv_rueck }, Sammelmaterial { lv_ausg }, Schutz { lv_schutz }| TO ct.
  IF gv_kurs IS NOT INITIAL.
    APPEND |Kurs P EUR/CHF zum Stichtag: { gv_kurs }| TO ct.
  ENDIF.

  IF lv_angelegt > 0 OR lv_testok > 0 OR lv_schutz > 0.
    APPEND '' TO ct.
    IF p_test = abap_true.
      APPEND 'TESTLAUF OK (wuerde angelegt)' TO ct.
    ELSEIF lv_schutz > 0.
      APPEND 'NICHT ANGELEGT (SCHUTZ)' TO ct.
    ELSE.
      APPEND 'ANGELEGT' TO ct.
    ENDIF.
    APPEND |{ 'Material' WIDTH = 19 }{ 'Infosatz' WIDTH = 11 }{ 'Fall' WIDTH = 5 }| &&
           |{ 'Quelle' WIDTH = 16 }{ 'Waehr' WIDTH = 6 }{ 'Quellpreis' WIDTH = 13 }| &&
           |{ 'Preis EUR' WIDTH = 13 }{ 'LTSNR' WIDTH = 6 }Toleranz unter/ueber| TO ct.
    LOOP AT gt_mat INTO ls_mat
      WHERE status = 'ANGELEGT' OR status = 'TEST_OK' OR status = 'SCHUTZ'.
      lv_m = condense( |{ ls_mat-matnr ALPHA = OUT }| ).
      CASE ls_mat-tol_knmt.
        WHEN 'E'.
          lv_tol = |{ ls_mat-untto } / { ls_mat-uebto } (KNMT)|.
        WHEN 'M'.
          lv_tol = |{ ls_mat-untto } / { ls_mat-uebto } (KNMT mehrere)|.
        WHEN OTHERS.
          lv_tol = |{ ls_mat-untto } / { ls_mat-uebto }|.
      ENDCASE.
      APPEND |{ lv_m WIDTH = 19 }{ ls_mat-infnr WIDTH = 11 }{ ls_mat-fall WIDTH = 5 }| &&
             |{ ls_mat-quelle WIDTH = 16 }{ ls_mat-konwa WIDTH = 6 }| &&
             |{ ls_mat-preis_q WIDTH = 12 ALIGN = RIGHT } { ls_mat-preis WIDTH = 12 ALIGN = RIGHT } | &&
             |{ ls_mat-ltsnr WIDTH = 6 }{ lv_tol }| TO ct.
      IF ls_mat-stufen IS NOT INITIAL.
        CLEAR lv_staffel.
        LOOP AT ls_mat-stufen INTO DATA(ls_st).
          lv_staffel = |{ lv_staffel } { ls_st-kstbm DECIMALS = 0 } ST { ls_st-eur };|.
        ENDLOOP.
        APPEND |{ '' WIDTH = 19 }Staffel EUR:{ lv_staffel }| TO ct.
      ENDIF.
      IF ls_mat-status = 'SCHUTZ'.
        APPEND |{ '' WIDTH = 19 }{ ls_mat-grund }| TO ct.
      ENDIF.
    ENDLOOP.
  ENDIF.

  LOOP AT gt_mat TRANSPORTING NO FIELDS WHERE tol_knmt = 'M'.
    APPEND '' TO ct.
    APPEND 'TOLERANZ NICHT EINDEUTIG (Infosatz mit 0/0, bitte pruefen)' TO ct.
    LOOP AT gt_mat INTO ls_mat WHERE tol_knmt = 'M'.
      lv_m = condense( |{ ls_mat-matnr ALPHA = OUT }| ).
      APPEND |{ lv_m WIDTH = 19 }{ ls_mat-status WIDTH = 12 }{ ls_mat-tol_grund }| TO ct.
    ENDLOOP.
    EXIT.
  ENDLOOP.

  IF lv_kein > 0.
    APPEND '' TO ct.
    APPEND 'KEIN PREIS (nicht angelegt)' TO ct.
    LOOP AT gt_mat INTO ls_mat WHERE status = 'KEIN_PREIS'.
      IF iv_mail = abap_true AND ls_mat-neu = abap_false.
        CONTINUE.
      ENDIF.
      lv_m = condense( |{ ls_mat-matnr ALPHA = OUT }| ).
      IF ls_mat-neu = abap_true.
        APPEND |{ lv_m WIDTH = 19 }neu   { ls_mat-grund }| TO ct.
      ELSE.
        APPEND |{ lv_m WIDTH = 19 }      { ls_mat-grund }| TO ct.
      ENDIF.
    ENDLOOP.
    IF iv_mail = abap_true AND lv_kein > lv_kein_neu.
      APPEND |{ lv_kein - lv_kein_neu } weitere schon frueher gemeldet (Liste im Spool)| TO ct.
    ENDIF.
  ENDIF.

  IF lv_fehler > 0.
    APPEND '' TO ct.
    APPEND 'FEHLER' TO ct.
    LOOP AT gt_mat INTO ls_mat WHERE status = 'FEHLER'.
      lv_m = condense( |{ ls_mat-matnr ALPHA = OUT }| ).
      APPEND |{ lv_m WIDTH = 19 }{ ls_mat-grund }| TO ct.
    ENDLOOP.
  ENDIF.

  IF gt_hinweis IS NOT INITIAL.
    APPEND '' TO ct.
    APPEND 'HINWEISE (ohne Wirkung)' TO ct.
    LOOP AT gt_hinweis INTO DATA(ls_h).
      lv_m = condense( |{ ls_h-matnr ALPHA = OUT }| ).
      APPEND |{ lv_m WIDTH = 19 }{ ls_h-text }| TO ct.
    ENDLOOP.
  ENDIF.
ENDFORM.

*&---------------------------------------------------------------------*
*& Mail ueber CL_BCS (Muster Z_SYSTEM_MONITOR)
*&---------------------------------------------------------------------*
FORM mail.
  DATA: lt_text    TYPE ty_zeilen,
        lt_body    TYPE soli_tab,
        ls_body    TYPE soli,
        lt_adr     TYPE STANDARD TABLE OF ad_smtpadr WITH EMPTY KEY,
        lt_eigen   TYPE STANDARD TABLE OF ad_smtpadr WITH EMPTY KEY,
        lv_adr     TYPE ad_smtpadr,
        lv_subject TYPE so_obj_des,
        lv_anz     TYPE i,
        lv_relevant TYPE abap_bool,
        lv_unterdr TYPE i.

  IF s_mail[] IS INITIAL.
    gv_mailinfo = 'Keine Mail (kein Empfaenger gewaehlt)'.
    RETURN.
  ENDIF.
  LOOP AT gt_mat TRANSPORTING NO FIELDS
    WHERE status = 'ANGELEGT' OR status = 'FEHLER' OR status = 'SCHUTZ'
       OR ( status = 'KEIN_PREIS' AND neu = abap_true ).
    lv_relevant = abap_true.
    EXIT.
  ENDLOOP.
  IF p_test IS INITIAL AND lv_relevant = abap_false.
    gv_mailinfo = 'Keine Mail (nichts angelegt, keine neuen Faelle ohne Preis, keine Fehler)'.
    RETURN.
  ENDIF.

* Ausserhalb P76 nur an die eigene SU01-Adresse (Testmails nie an Dritte)
  IF sy-sysid <> 'P76'.
    SELECT a~smtp_addr FROM usr21 AS u
      INNER JOIN adr6 AS a ON a~addrnumber = u~addrnumber
                          AND a~persnumber = u~persnumber
      WHERE u~bname = @sy-uname
      INTO TABLE @lt_eigen.
    LOOP AT lt_eigen ASSIGNING FIELD-SYMBOL(<lv_eigen>).
      TRANSLATE <lv_eigen> TO LOWER CASE.
    ENDLOOP.
  ENDIF.
  LOOP AT s_mail INTO DATA(ls_mail) WHERE sign = 'I' AND option = 'EQ'.
    lv_adr = ls_mail-low.
    TRANSLATE lv_adr TO LOWER CASE.
    IF sy-sysid <> 'P76' AND NOT line_exists( lt_eigen[ table_line = lv_adr ] ).
      lv_unterdr = lv_unterdr + 1.
      CONTINUE.
    ENDIF.
    APPEND ls_mail-low TO lt_adr.
  ENDLOOP.
  IF lt_adr IS INITIAL.
    gv_mailinfo = |Keine Mail: { lv_unterdr } Empfaenger ausserhalb P76 unterdrueckt (nur eigene SU01-Adresse erlaubt)|.
    RETURN.
  ENDIF.

  PERFORM text_aufbauen USING abap_true CHANGING lt_text.
  LOOP AT lt_text INTO DATA(lv_zeile).
    ls_body-line = lv_zeile.
    APPEND ls_body TO lt_body.
  ENDLOOP.

  LOOP AT gt_mat TRANSPORTING NO FIELDS WHERE status = 'ANGELEGT' OR status = 'TEST_OK'.
    lv_anz = lv_anz + 1.
  ENDLOOP.
  IF p_test = abap_true.
    lv_subject = |TEST { sy-sysid } Infosatz 70953/1200: { lv_anz } ok|.
  ELSE.
    lv_subject = |{ sy-sysid } Infosatz 70953/1200: { lv_anz } angelegt|.
  ENDIF.

  TRY.
      DATA(lo_req) = cl_bcs=>create_persistent( ).
      DATA(lo_doc) = cl_document_bcs=>create_document(
                       i_type    = 'RAW'
                       i_text    = lt_body
                       i_subject = lv_subject ).
      lo_req->set_document( lo_doc ).
      LOOP AT lt_adr INTO lv_adr.
        lo_req->add_recipient( cl_cam_address_bcs=>create_internet_address( lv_adr ) ).
      ENDLOOP.
      lo_req->set_send_immediately( abap_true ).
      lo_req->send( ).
      COMMIT WORK.
      gv_mailinfo = |Mail an { lines( lt_adr ) } Empfaenger uebergeben (SOST)|.
      IF lv_unterdr > 0.
        gv_mailinfo = |{ gv_mailinfo }, { lv_unterdr } ausserhalb P76 unterdrueckt|.
      ENDIF.
    CATCH cx_bcs INTO DATA(lx_bcs).
      gv_mailinfo = |Mail nicht gesendet: { lx_bcs->get_text( ) }|.
  ENDTRY.
ENDFORM.

*&---------------------------------------------------------------------*
*& Liste (Spool im Hintergrund)
*&---------------------------------------------------------------------*
FORM protokoll.
  DATA lt_text TYPE ty_zeilen.

  PERFORM text_aufbauen USING abap_false CHANGING lt_text.
  LOOP AT lt_text INTO DATA(lv_zeile).
    WRITE / lv_zeile.
  ENDLOOP.
  SKIP.
  WRITE / gv_mailinfo.
ENDFORM.
