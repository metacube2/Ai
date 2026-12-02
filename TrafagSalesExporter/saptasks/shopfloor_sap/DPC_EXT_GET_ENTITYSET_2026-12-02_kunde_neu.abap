*&---------------------------------------------------------------------*
*& DPC_EXT: Daten fuer das EntitySet FinanzJournalSet
*& Klasse : ZCL_ZPOWERBI_EINKAUF_DPC_EXT
*& Methode: /IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET  (redefiniert)
*& Stand  : 2026-09-10
*&
*& ACHTUNG, das ist die GENERISCHE Methode. Ueber sie laufen ALLE rund 25
*& EntitySets dieses Service. Deshalb behandelt der CASE ausschliesslich
*& FinanzJournalSet und reicht jeden anderen Aufruf unveraendert an
*& super-> durch. Wer den WHEN OTHERS-Zweig entfernt oder einen Parameter
*& vergisst, legt den ganzen Service lahm.
*&
*& Die Signatur ist am 2026-09-10 aus /IWBEP/IF_MGW_APPL_SRV_RUNTIMEiu
*& gelesen und nicht geraten.
*&
*& Fachliche Vorgabe Andreas, 2026-09-10: Die Schweiz hat ueber 5 Mio
*& Zeitbuchungszeilen je Jahr. Sie laufen als Belegart CO und bleiben
*& hier grundsaetzlich draussen. Fuer den ersten Entwurf fragt der Client
*& ohnehin nur Buchungskreis 1200 ab.
*&---------------------------------------------------------------------*

METHOD /iwbep/if_mgw_appl_srv_runtime~get_entityset.

  DATA: lt_out   TYPE STANDARD TABLE OF zstr_fin_journal,
        ls_out   TYPE zstr_fin_journal,
        lt_bukrs TYPE RANGE OF bkpf-bukrs,
        lt_gjahr TYPE RANGE OF bkpf-gjahr,
        lt_budat TYPE RANGE OF bkpf-budat,
        lt_blart TYPE RANGE OF bkpf-blart,
        lt_monat TYPE RANGE OF bkpf-monat,
        ls_r_bukrs LIKE LINE OF lt_bukrs,
        ls_r_gjahr LIKE LINE OF lt_gjahr,
        ls_r_budat LIKE LINE OF lt_budat,
        ls_r_blart LIKE LINE OF lt_blart,
        ls_r_monat LIKE LINE OF lt_monat,
        lv_budat_lo TYPE bkpf-budat,
        lv_budat_hi TYPE bkpf-budat,
        lv_tage  TYPE i,
        lv_max   TYPE i,
        lv_skip  TYPE i,
        lv_zeile TYPE i.

  FIELD-SYMBOLS: <ls_filter> LIKE LINE OF it_filter_select_options,
                 <ls_option> TYPE /iwbep/s_cod_select_option.

* HR-Kennzahlen, docs/abap/ZHR_KPI_DPC_GET_ENTITYSET_ADD.abap

  IF iv_entity_set_name = 'HrKpiSet'.

    DATA: lt_hr_out   TYPE STANDARD TABLE OF zstr_hr_kpi,
          ls_hr_out   TYPE zstr_hr_kpi,
          lt_hr_0001  TYPE STANDARD TABLE OF pa0001,
          ls_hr_0001  TYPE pa0001,
          lt_hr_0002  TYPE SORTED TABLE OF pa0002 WITH NON-UNIQUE KEY pernr,
          ls_hr_0002  TYPE pa0002,
          lt_hr_0007  TYPE SORTED TABLE OF pa0007 WITH NON-UNIQUE KEY pernr,
          ls_hr_0007  TYPE pa0007,
          lt_hr_2001  TYPE STANDARD TABLE OF pa2001,
          ls_hr_2001  TYPE pa2001,
          lv_hr_gjahr TYPE gjahr,
          lv_hr_monat TYPE monat,
          lv_hr_von   TYPE datum,
          lv_hr_bis   TYPE datum,
          lv_hr_avon  TYPE datum,
          lv_hr_abis  TYPE datum,
          lv_hr_tage  TYPE p LENGTH 7 DECIMALS 2,
          lv_hr_skip  TYPE i,
          lv_hr_max   TYPE i,
          lv_hr_zeile TYPE i.

    FIELD-SYMBOLS: <ls_hr_filter> LIKE LINE OF it_filter_select_options,
                   <ls_hr_option> TYPE /iwbep/s_cod_select_option.

*   Vorgabe: laufender Monat.
    lv_hr_gjahr = sy-datum(4).
    lv_hr_monat = sy-datum+4(2).

    LOOP AT it_filter_select_options ASSIGNING <ls_hr_filter>.
      LOOP AT <ls_hr_filter>-select_options ASSIGNING <ls_hr_option>
           WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_hr_filter>-property ).
          WHEN 'GJAHR'.
            lv_hr_gjahr = <ls_hr_option>-low.
          WHEN 'MONAT'.
            lv_hr_monat = <ls_hr_option>-low.
          WHEN OTHERS.  " bewusst ignoriert statt zu raten
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

    CONCATENATE lv_hr_gjahr lv_hr_monat '01' INTO lv_hr_von.
    CALL FUNCTION 'RP_LAST_DAY_OF_MONTHS'
      EXPORTING
        day_in            = lv_hr_von
      IMPORTING
        last_day_of_month = lv_hr_bis
      EXCEPTIONS
        day_in_no_date    = 1
        OTHERS            = 2.
    IF sy-subrc <> 0.
*     Ungueltiger Monat im Filter: leere Antwort statt Kurzdump.
      copy_data_to_ref( EXPORTING is_data = lt_hr_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.

*   Organisatorische Zuordnung zum Stichtag Monatsende.
    SELECT * FROM pa0001 INTO TABLE lt_hr_0001
      WHERE begda <= lv_hr_bis
        AND endda >= lv_hr_bis.

    IF lt_hr_0001 IS NOT INITIAL.
      SELECT * FROM pa0002 INTO TABLE lt_hr_0002
        FOR ALL ENTRIES IN lt_hr_0001
        WHERE pernr = lt_hr_0001-pernr
          AND begda <= lv_hr_bis
          AND endda >= lv_hr_bis.

      SELECT * FROM pa0007 INTO TABLE lt_hr_0007
        FOR ALL ENTRIES IN lt_hr_0001
        WHERE pernr = lt_hr_0001-pernr
          AND begda <= lv_hr_bis
          AND endda >= lv_hr_bis.

*     Nur die Unfallarten; Krankheit und Ferien liest das Cockpit aus Rexx.
      SELECT * FROM pa2001 INTO TABLE lt_hr_2001
        FOR ALL ENTRIES IN lt_hr_0001
        WHERE pernr = lt_hr_0001-pernr
          AND begda <= lv_hr_bis
          AND endda >= lv_hr_von
          AND awart IN ('0280','0290','0300','0310','0350','0360').
    ENDIF.

    LOOP AT lt_hr_0001 INTO ls_hr_0001.
      CLEAR ls_hr_out.
      ls_hr_out-pernr = ls_hr_0001-pernr.
      ls_hr_out-gjahr = lv_hr_gjahr.
      ls_hr_out-monat = lv_hr_monat.
      ls_hr_out-bukrs = ls_hr_0001-bukrs.
      ls_hr_out-werks = ls_hr_0001-werks.
      ls_hr_out-btrtl = ls_hr_0001-btrtl.
      ls_hr_out-persg = ls_hr_0001-persg.
      ls_hr_out-persk = ls_hr_0001-persk.
      ls_hr_out-plans = ls_hr_0001-plans.
      ls_hr_out-stell = ls_hr_0001-stell.
      ls_hr_out-abkrs = ls_hr_0001-abkrs.

      READ TABLE lt_hr_0002 INTO ls_hr_0002 WITH TABLE KEY pernr = ls_hr_0001-pernr.
      IF sy-subrc = 0.
        ls_hr_out-gesch = ls_hr_0002-gesch.
      ENDIF.

      READ TABLE lt_hr_0007 INTO ls_hr_0007 WITH TABLE KEY pernr = ls_hr_0001-pernr.
      IF sy-subrc = 0.
        ls_hr_out-teilk = ls_hr_0007-teilk.
        ls_hr_out-empct = ls_hr_0007-empct.
      ENDIF.

*     Unfalltage wie im Report: Kalendertage, auf den Monat beschnitten.
      LOOP AT lt_hr_2001 INTO ls_hr_2001 WHERE pernr = ls_hr_0001-pernr.
        lv_hr_avon = ls_hr_2001-begda.
        lv_hr_abis = ls_hr_2001-endda.
        IF lv_hr_avon < lv_hr_von.
          lv_hr_avon = lv_hr_von.
        ENDIF.
        IF lv_hr_abis > lv_hr_bis.
          lv_hr_abis = lv_hr_bis.
        ENDIF.
        lv_hr_tage = lv_hr_abis - lv_hr_avon + 1.
        IF lv_hr_tage < 0.
          lv_hr_tage = 0.
        ENDIF.
        CASE ls_hr_2001-awart.
          WHEN '0350' OR '0360'.
            ls_hr_out-nbu_tage = ls_hr_out-nbu_tage + lv_hr_tage.
          WHEN OTHERS.  " 0280, 0290, 0300, 0310
            ls_hr_out-bu_tage = ls_hr_out-bu_tage + lv_hr_tage.
        ENDCASE.
      ENDLOOP.

      APPEND ls_hr_out TO lt_hr_out.
    ENDLOOP.

    SORT lt_hr_out BY pernr.
*   PA0001 kann zum Stichtag mehr als einen Satz je Person haben (Splits);
*   der Leser erwartet eine Zeile je Person.
    DELETE ADJACENT DUPLICATES FROM lt_hr_out COMPARING pernr.

    IF is_paging-skip > 0.
      lv_hr_skip = is_paging-skip.
      DELETE lt_hr_out TO lv_hr_skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_hr_max = is_paging-top.
      DESCRIBE TABLE lt_hr_out LINES lv_hr_zeile.
      IF lv_hr_zeile > lv_hr_max.
        lv_hr_max = lv_hr_max + 1.
        DELETE lt_hr_out FROM lv_hr_max.
      ENDIF.
    ENDIF.

    copy_data_to_ref( EXPORTING is_data = lt_hr_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* HR-Abwesenheiten, docs/abap/ZHR_ABSENZ_DPC_GET_ENTITYSET_ADD.abap

  IF iv_entity_set_name = 'HrAbsenzSet'.

    DATA: lt_ha_out   TYPE STANDARD TABLE OF zstr_hr_absenz,
          ls_ha_out   TYPE zstr_hr_absenz,
          lt_ha_2001  TYPE STANDARD TABLE OF pa2001,
          ls_ha_2001  TYPE pa2001,
          lv_ha_gjahr TYPE gjahr,
          lv_ha_von   TYPE datum,
          lv_ha_bis   TYPE datum,
          lv_ha_skip  TYPE i,
          lv_ha_max   TYPE i,
          lv_ha_zeile TYPE i.

    FIELD-SYMBOLS: <ls_ha_filter> LIKE LINE OF it_filter_select_options,
                   <ls_ha_option> TYPE /iwbep/s_cod_select_option.

*   Vorgabe: laufendes Jahr.
    lv_ha_gjahr = sy-datum(4).

    LOOP AT it_filter_select_options ASSIGNING <ls_ha_filter>.
      LOOP AT <ls_ha_filter>-select_options ASSIGNING <ls_ha_option>
           WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_ha_filter>-property ).
          WHEN 'GJAHR'.
            lv_ha_gjahr = <ls_ha_option>-low.
          WHEN OTHERS.  " bewusst ignoriert statt zu raten
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

    CONCATENATE lv_ha_gjahr '0101' INTO lv_ha_von.
    CONCATENATE lv_ha_gjahr '1231' INTO lv_ha_bis.

    SELECT * FROM pa2001 INTO TABLE lt_ha_2001
      WHERE begda <= lv_ha_bis
        AND endda >= lv_ha_von
        AND sprps = space.

    LOOP AT lt_ha_2001 INTO ls_ha_2001.
      CLEAR ls_ha_out.
      ls_ha_out-pernr = ls_ha_2001-pernr.
      ls_ha_out-gjahr = lv_ha_gjahr.
      ls_ha_out-awart = ls_ha_2001-awart.
      ls_ha_out-begda = ls_ha_2001-begda.
      ls_ha_out-endda = ls_ha_2001-endda.
      ls_ha_out-seqnr = ls_ha_2001-seqnr.
      ls_ha_out-abwtg = ls_ha_2001-abwtg.
      ls_ha_out-stdaz = ls_ha_2001-stdaz.
      ls_ha_out-kaltg = ls_ha_2001-kaltg.
      APPEND ls_ha_out TO lt_ha_out.
    ENDLOOP.

*   Feste Reihenfolge, damit $skip/$top ueber die Seiten stabil bleiben.
    SORT lt_ha_out BY pernr begda awart endda seqnr.

    IF is_paging-skip > 0.
      lv_ha_skip = is_paging-skip.
      DELETE lt_ha_out TO lv_ha_skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_ha_max = is_paging-top.
      DESCRIBE TABLE lt_ha_out LINES lv_ha_zeile.
      IF lv_ha_zeile > lv_ha_max.
        lv_ha_max = lv_ha_max + 1.
        DELETE lt_ha_out FROM lv_ha_max.
      ENDIF.
    ENDIF.

    copy_data_to_ref( EXPORTING is_data = lt_ha_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Logistik live, docs/abap/ZLOG_LIVE_DPC_GET_ENTITYSET_ADD.abap

* Einkauf Kontrakte und LZ-Codes, docs/abap/ZEINK_KONTRAKT_ADD.abap
  IF iv_entity_set_name = 'EinkKontraktSet'.
    TYPES: BEGIN OF ty_ek_pos,
             ebeln TYPE ekko-ebeln,
             bukrs TYPE ekko-bukrs,
             bsart TYPE ekko-bsart,
             lifnr TYPE ekko-lifnr,
             waers TYPE ekko-waers,
             wkurs TYPE ekko-wkurs,
             kdatb TYPE ekko-kdatb,
             kdate TYPE ekko-kdate,
             ebelp TYPE ekpo-ebelp,
             matnr TYPE ekpo-matnr,
             txz01 TYPE ekpo-txz01,
             matkl TYPE ekpo-matkl,
             meins TYPE ekpo-meins,
             ktmng TYPE ekpo-ktmng,
             netpr TYPE ekpo-netpr,
             peinh TYPE ekpo-peinh,
             zwert TYPE ekpo-zwert,
           END OF ty_ek_pos.
    TYPES: BEGIN OF ty_ek_abr,
             ebeln TYPE ekab-ebeln,
             ebelp TYPE ekab-ebelp,
             konnr TYPE ekab-konnr,
             ktpnr TYPE ekab-ktpnr,
             menge TYPE ekab-menge,
             netwr TYPE ekab-netwr,
           END OF ty_ek_abr.
    TYPES: BEGIN OF ty_ek_sum,
             konnr TYPE ekab-konnr,
             ktpnr TYPE ekab-ktpnr,
             menge TYPE ekab-menge,
             netwr TYPE ekab-netwr,
           END OF ty_ek_sum.
    DATA: lt_ek_out   TYPE STANDARD TABLE OF zstr_eink_kontrakt,
          ls_ek_out   TYPE zstr_eink_kontrakt,
          lt_ek_pos   TYPE STANDARD TABLE OF ty_ek_pos,
          ls_ek_pos   TYPE ty_ek_pos,
          lt_ek_abr   TYPE STANDARD TABLE OF ty_ek_abr,
          ls_ek_abr   TYPE ty_ek_abr,
          lt_ek_sum   TYPE HASHED TABLE OF ty_ek_sum WITH UNIQUE KEY konnr ktpnr,
          ls_ek_sum   TYPE ty_ek_sum,
          lr_ek_bukrs TYPE RANGE OF bukrs,
          ls_ek_bukrs LIKE LINE OF lr_ek_bukrs,
          lv_ek_max   TYPE i.
    FIELD-SYMBOLS: <ls_ek_f> LIKE LINE OF it_filter_select_options,
                   <ls_ek_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_ek_f>.
      LOOP AT <ls_ek_f>-select_options ASSIGNING <ls_ek_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_ek_f>-property ).
          WHEN 'BUKRS'.
            ls_ek_bukrs-sign = 'I'.
            ls_ek_bukrs-option = 'EQ'.
            ls_ek_bukrs-low = <ls_ek_o>-low.
            APPEND ls_ek_bukrs TO lr_ek_bukrs.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

    SELECT k~ebeln k~bukrs k~bsart k~lifnr k~waers k~wkurs k~kdatb k~kdate
           p~ebelp p~matnr p~txz01 p~matkl p~meins p~ktmng p~netpr p~peinh p~zwert
      FROM ekko AS k INNER JOIN ekpo AS p ON p~ebeln = k~ebeln
      INTO TABLE lt_ek_pos UP TO 20000 ROWS
      WHERE k~bstyp = 'K'
        AND k~loekz = space
        AND p~loekz = space
        AND k~bukrs IN lr_ek_bukrs.

    IF lt_ek_pos IS NOT INITIAL.
*     Abrufbeleg (EBELN/EBELP) mitlesen: FOR ALL ENTRIES entfernt sonst gleiche Zeilen und zaehlt zu wenig.
      SELECT ebeln ebelp konnr ktpnr menge netwr FROM ekab INTO TABLE lt_ek_abr
        FOR ALL ENTRIES IN lt_ek_pos
        WHERE konnr = lt_ek_pos-ebeln
          AND ktpnr = lt_ek_pos-ebelp
          AND loekz = space.
      LOOP AT lt_ek_abr INTO ls_ek_abr.
        ls_ek_sum-konnr = ls_ek_abr-konnr.
        ls_ek_sum-ktpnr = ls_ek_abr-ktpnr.
        ls_ek_sum-menge = ls_ek_abr-menge.
        ls_ek_sum-netwr = ls_ek_abr-netwr.
        COLLECT ls_ek_sum INTO lt_ek_sum.
      ENDLOOP.
    ENDIF.

    LOOP AT lt_ek_pos INTO ls_ek_pos.
      CLEAR ls_ek_out.
      ls_ek_out-ebeln = ls_ek_pos-ebeln.
      ls_ek_out-ebelp = ls_ek_pos-ebelp.
      ls_ek_out-bukrs = ls_ek_pos-bukrs.
      ls_ek_out-bsart = ls_ek_pos-bsart.
      ls_ek_out-lifnr = ls_ek_pos-lifnr.
      ls_ek_out-matnr = ls_ek_pos-matnr.
      ls_ek_out-txz01 = ls_ek_pos-txz01.
      ls_ek_out-matkl = ls_ek_pos-matkl.
      ls_ek_out-waers = ls_ek_pos-waers.
      ls_ek_out-wkurs = |{ ls_ek_pos-wkurs }|.
      ls_ek_out-kdatb = ls_ek_pos-kdatb.
      ls_ek_out-kdate = ls_ek_pos-kdate.
      ls_ek_out-meins = ls_ek_pos-meins.
      ls_ek_out-ktmng = |{ ls_ek_pos-ktmng }|.
      ls_ek_out-netpr = |{ ls_ek_pos-netpr }|.
      ls_ek_out-peinh = |{ ls_ek_pos-peinh }|.
      ls_ek_out-zwert = |{ ls_ek_pos-zwert }|.
      CLEAR ls_ek_sum.
      READ TABLE lt_ek_sum INTO ls_ek_sum WITH TABLE KEY konnr = ls_ek_pos-ebeln ktpnr = ls_ek_pos-ebelp.
      ls_ek_out-abmng = |{ ls_ek_sum-menge }|.
      ls_ek_out-abwrt = |{ ls_ek_sum-netwr }|.
      APPEND ls_ek_out TO lt_ek_out.
    ENDLOOP.

    SORT lt_ek_out BY ebeln ebelp.
    IF is_paging-skip > 0.
      DELETE lt_ek_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_ek_max = is_paging-top + 1.
      DELETE lt_ek_out FROM lv_ek_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_ek_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

  IF iv_entity_set_name = 'EinkMatLzSet'.
    DATA: lt_lz_out TYPE STANDARD TABLE OF zstr_eink_matlz,
          lv_lz_max TYPE i.
    SELECT matnr zzlzcod zzlzcodsort FROM mara INTO TABLE lt_lz_out
      WHERE zzlzcod <> space OR zzlzcodsort <> space.
    SORT lt_lz_out BY matnr.
    IF is_paging-skip > 0.
      DELETE lt_lz_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_lz_max = is_paging-top + 1.
      DELETE lt_lz_out FROM lv_lz_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_lz_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Operations (Shopfloor), docs/abap/ZSHOP_ADD.abap
  IF iv_entity_set_name = 'ShopZd05Set'.
    TYPES: BEGIN OF ty_sh_bd,
             bdter TYPE d,
             plumi TYPE c LENGTH 1,
             bdmng TYPE p LENGTH 13 DECIMALS 3,
           END OF ty_sh_bd.
    DATA: lt_sh_out   TYPE STANDARD TABLE OF zstr_shop_zd05,
          ls_sh_out   TYPE zstr_shop_zd05,
          lv_sh_werks TYPE werks_d,
          lv_sh_dispo TYPE dispo,
          lt_sh_marc  TYPE STANDARD TABLE OF marc,
          ls_sh_marc  TYPE marc,
          lt_sh_bd    TYPE STANDARD TABLE OF ty_sh_bd,
          ls_sh_bd    TYPE ty_sh_bd,
          lt_sh_resb  TYPE STANDARD TABLE OF resb,
          ls_sh_resb  TYPE resb,
          lt_sh_vbbe  TYPE STANDARD TABLE OF vbbe,
          ls_sh_vbbe  TYPE vbbe,
          lt_sh_ekpo  TYPE STANDARD TABLE OF ekpo,
          ls_sh_ekpo  TYPE ekpo,
          lt_sh_eket  TYPE STANDARD TABLE OF eket,
          ls_sh_eket  TYPE eket,
          lt_sh_verb  TYPE STANDARD TABLE OF iverb,
          ls_sh_verb  TYPE iverb,
          lv_sh_lbkum TYPE mbew-lbkum,
          lv_sh_ende  TYPE d,
          lv_sh_udek  TYPE d,
          lv_sh_von   TYPE d,
          lv_sh_bis   TYPE d,
          lv_sh_verbr TYPE p LENGTH 15 DECIMALS 3,
          lv_sh_q1    TYPE p LENGTH 15 DECIMALS 3,
          lv_sh_q2    TYPE p LENGTH 15 DECIMALS 3,
          lv_sh_q3    TYPE p LENGTH 15 DECIMALS 3,
          lv_sh_q4    TYPE p LENGTH 15 DECIMALS 3,
          lv_sh_vbwbz TYPE zmm_check_umterm-zzvbwbz,
          lv_sh_opt   TYPE zmm_check_umterm-zzsibe_opt,
          lv_sh_ant   TYPE zmm_check_umterm-zzantpl,
          lv_sh_idx   TYPE i,
          lv_sh_skip  TYPE i,
          lv_sh_max   TYPE i.
    FIELD-SYMBOLS: <ls_sh_f> LIKE LINE OF it_filter_select_options,
                   <ls_sh_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_sh_f>.
      LOOP AT <ls_sh_f>-select_options ASSIGNING <ls_sh_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_sh_f>-property ).
          WHEN 'WERKS'. lv_sh_werks = <ls_sh_o>-low.
          WHEN 'DISPO'. lv_sh_dispo = <ls_sh_o>-low.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.
    IF lv_sh_werks IS INITIAL OR lv_sh_dispo IS INITIAL.
      copy_data_to_ref( EXPORTING is_data = lt_sh_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.

*   Verbrauchszeitraum wie ZD05: Ende Vormonat, 360 Tage zurueck, auf Monatsanfang
    lv_sh_bis = sy-datum.
    WHILE lv_sh_bis+4(2) = sy-datum+4(2).
      lv_sh_bis = lv_sh_bis - 1.
    ENDWHILE.
    lv_sh_von = lv_sh_bis - 360.
    lv_sh_von+6(2) = '01'.

    SELECT * FROM marc INTO TABLE lt_sh_marc
      WHERE werks = lv_sh_werks
        AND dispo = lv_sh_dispo
        AND disgr = '0011'.

    LOOP AT lt_sh_marc INTO ls_sh_marc.
      CLEAR: ls_sh_out, lv_sh_udek.
      lv_sh_ende = sy-datum + ls_sh_marc-plifz.
      SELECT SINGLE lbkum FROM mbew INTO lv_sh_lbkum
        WHERE matnr = ls_sh_marc-matnr AND bwkey = ls_sh_marc-werks AND bwtar = space.
      CHECK sy-subrc = 0.

      REFRESH lt_sh_bd.
      SELECT * FROM resb INTO TABLE lt_sh_resb
        WHERE matnr = ls_sh_marc-matnr AND werks = ls_sh_marc-werks
          AND xloek = space AND kzear = space AND bdter <= lv_sh_ende
          AND schgt = space AND dumps = space AND shkzg = 'H'.
      LOOP AT lt_sh_resb INTO ls_sh_resb.
        ls_sh_bd-bdter = ls_sh_resb-bdter.
        ls_sh_bd-bdmng = ls_sh_resb-bdmng - ls_sh_resb-enmng.
        ls_sh_bd-plumi = '2'.
        APPEND ls_sh_bd TO lt_sh_bd.
      ENDLOOP.
      SELECT * FROM vbbe INTO TABLE lt_sh_vbbe
        WHERE matnr = ls_sh_marc-matnr AND werks = ls_sh_marc-werks
          AND sobkz = space AND mbdat <= lv_sh_ende.
      LOOP AT lt_sh_vbbe INTO ls_sh_vbbe.
        ls_sh_bd-bdter = ls_sh_vbbe-mbdat.
        ls_sh_bd-bdmng = ls_sh_vbbe-omeng.
        ls_sh_bd-plumi = '2'.
        APPEND ls_sh_bd TO lt_sh_bd.
      ENDLOOP.
      SELECT * FROM ekpo INTO TABLE lt_sh_ekpo
        WHERE matnr = ls_sh_marc-matnr AND werks = ls_sh_marc-werks
          AND ( bstyp = 'F' OR bstyp = 'L' ) AND loekz = space AND elikz = space.
      LOOP AT lt_sh_ekpo INTO ls_sh_ekpo.
        SELECT * FROM eket INTO TABLE lt_sh_eket
          WHERE ebeln = ls_sh_ekpo-ebeln AND ebelp = ls_sh_ekpo-ebelp.
        LOOP AT lt_sh_eket INTO ls_sh_eket.
          CHECK ls_sh_eket-wemng < ls_sh_eket-menge.
          ls_sh_bd-bdter = ls_sh_eket-eindt.
          ls_sh_bd-bdmng = ls_sh_eket-menge - ls_sh_eket-wemng.
          ls_sh_bd-plumi = '1'.
          APPEND ls_sh_bd TO lt_sh_bd.
        ENDLOOP.
      ENDLOOP.

      SORT lt_sh_bd BY bdter plumi.
      LOOP AT lt_sh_bd INTO ls_sh_bd.
        IF ls_sh_bd-plumi = '1'.
          lv_sh_lbkum = lv_sh_lbkum + ls_sh_bd-bdmng.
        ELSE.
          lv_sh_lbkum = lv_sh_lbkum - ls_sh_bd-bdmng.
        ENDIF.
        IF lv_sh_lbkum < 0.
          lv_sh_udek = ls_sh_bd-bdter.
          EXIT.
        ENDIF.
      ENDLOOP.
      CHECK lv_sh_udek IS NOT INITIAL.

      ls_sh_out-werks  = ls_sh_marc-werks.
      ls_sh_out-matnr  = ls_sh_marc-matnr.
      ls_sh_out-dispo  = ls_sh_marc-dispo.
      ls_sh_out-dismm  = ls_sh_marc-dismm.
      ls_sh_out-udek   = lv_sh_udek.
      SELECT SINGLE maktx FROM makt INTO ls_sh_out-maktx
        WHERE matnr = ls_sh_marc-matnr AND spras = sy-langu.
      SELECT SINGLE zzlzcod FROM mara INTO ls_sh_out-lzcode
        WHERE matnr = ls_sh_marc-matnr.

      CLEAR: lv_sh_verbr, lv_sh_q1, lv_sh_q2, lv_sh_q3, lv_sh_q4.
      REFRESH lt_sh_verb.
      CALL FUNCTION 'VERBRAUCH_LESEN'
        EXPORTING
          abdatum                  = lv_sh_von
          bisdatum                 = lv_sh_bis
          matnr                    = ls_sh_marc-matnr
          periv                    = ls_sh_marc-periv
          werks                    = ls_sh_marc-werks
          kzgek                    = 'X'
        TABLES
          ges_verb                 = lt_sh_verb
          ges_verb_kor             = lt_sh_verb
          ung_verb                 = lt_sh_verb
          ung_verb_kor             = lt_sh_verb
        EXCEPTIONS
          abdatum_before_range     = 1
          abdatum_greater_bisdatum = 2
          bisdatum_in_future       = 3
          calendar_not_complete    = 4
          consumption_not_found    = 5
          fv_not_found             = 6
          fv_period_error          = 7
          no_material              = 8
          no_plant                 = 9
          OTHERS                   = 10.
      LOOP AT lt_sh_verb INTO ls_sh_verb.
        lv_sh_idx = sy-tabix.
        lv_sh_verbr = lv_sh_verbr + ls_sh_verb-verb1.
        IF lv_sh_idx <= 3.
          lv_sh_q1 = lv_sh_q1 + ls_sh_verb-verb1.
        ELSEIF lv_sh_idx <= 6.
          lv_sh_q2 = lv_sh_q2 + ls_sh_verb-verb1.
        ELSEIF lv_sh_idx <= 9.
          lv_sh_q3 = lv_sh_q3 + ls_sh_verb-verb1.
        ELSEIF lv_sh_idx <= 12.
          lv_sh_q4 = lv_sh_q4 + ls_sh_verb-verb1.
        ENDIF.
      ENDLOOP.

*     Rechnung und Rundung wie ZD05 (ZMM_CHECK_UMTERMINIERUNG, Form anreichern_itab):
*     Zwischenwerte im Typ von ZMM_CHECK_UMTERM (DEC 8,0), Rundung bei jeder Zuweisung
      lv_sh_vbwbz = lv_sh_verbr * ( ls_sh_marc-plifz + ls_sh_marc-plifz ) / 365.
      lv_sh_opt = lv_sh_vbwbz.
      CLEAR lv_sh_ant.
      LOOP AT lt_sh_bd INTO ls_sh_bd WHERE plumi = '2' AND bdter <= lv_sh_ende.
        lv_sh_opt = lv_sh_opt - ls_sh_bd-bdmng.
        lv_sh_ant = lv_sh_ant + ls_sh_bd-bdmng.
      ENDLOOP.
      IF lv_sh_vbwbz > 0.
        lv_sh_ant = lv_sh_ant * 100 / lv_sh_vbwbz.
      ENDIF.
      IF lv_sh_opt < 0.
        lv_sh_opt = 0.
      ENDIF.
      ls_sh_out-verbr_wbz = lv_sh_vbwbz.
      ls_sh_out-sibe_opt  = lv_sh_opt.
      ls_sh_out-sibe_akt  = ls_sh_marc-eisbe.
      ls_sh_out-ant_plan  = lv_sh_ant.

      ls_sh_out-tendenz = 'G'.
      IF lv_sh_q4 < lv_sh_q3 AND lv_sh_q3 < lv_sh_q2 AND lv_sh_q2 < lv_sh_q1.
        ls_sh_out-tendenz = 'R'.
      ELSEIF lv_sh_q3 + lv_sh_q4 < lv_sh_q1 + lv_sh_q2.
        ls_sh_out-tendenz = 'Y'.
      ENDIF.
      APPEND ls_sh_out TO lt_sh_out.
    ENDLOOP.

    SORT lt_sh_out BY matnr.
    IF is_paging-skip > 0.
      DELETE lt_sh_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_sh_max = is_paging-top + 1.
      DELETE lt_sh_out FROM lv_sh_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_sh_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

  IF iv_entity_set_name = 'ShopAufSet'.
    DATA: lt_sa_out   TYPE STANDARD TABLE OF zstr_shop_auf,
          ls_sa_out   TYPE zstr_shop_auf,
          lv_sa_werks TYPE werks_d,
          lv_sa_datum TYPE d,
          lv_sa_bis   TYPE d,
          lv_sa_max   TYPE i,
          lv_sa_typ   TYPE char2,
          lv_sa_msg   TYPE bapi_msg,
          lt_sa_plaf  TYPE STANDARD TABLE OF plaf,
          ls_sa_plaf  TYPE plaf.
    TYPES: BEGIN OF ty_sa_fa,
             aufnr TYPE afko-aufnr,
             gltrp TYPE afko-gltrp,
             dispo TYPE afko-dispo,
             matnr TYPE afpo-matnr,
             psmng TYPE afpo-psmng,
             wemng TYPE afpo-wemng,
             meins TYPE afpo-meins,
           END OF ty_sa_fa.
    DATA: lt_sa_fa TYPE STANDARD TABLE OF ty_sa_fa,
          ls_sa_fa TYPE ty_sa_fa.
    TYPES: BEGIN OF ty_sa_vz,
             aufnr TYPE afko-aufnr,
             posnr TYPE afpo-posnr,
             gltrp TYPE afko-gltrp,
             dispo TYPE afko-dispo,
             matnr TYPE afpo-matnr,
             psmng TYPE afpo-psmng,
             meins TYPE afpo-meins,
           END OF ty_sa_vz.
    DATA: lt_sa_vz TYPE STANDARD TABLE OF ty_sa_vz,
          ls_sa_vz TYPE ty_sa_vz.
*   ZC22-Layoutfelder (PLAN_LAYOUTFILTER_2026-11-13): Statuszeile wie ZC22 FORM status_lang, Sprache D fest
    TYPES: BEGIN OF ty_sa_ao,
             aufnr TYPE aufk-aufnr,
             objnr TYPE aufk-objnr,
           END OF ty_sa_ao,
           BEGIN OF ty_sa_st,
             linep TYPE tj04-linep,
             statp TYPE tj04-statp,
             txt04 TYPE tj02t-txt04,
           END OF ty_sa_st.
    DATA: lv_sa_avo   TYPE char1,
          lt_sa_ao    TYPE SORTED TABLE OF ty_sa_ao WITH UNIQUE KEY aufnr,
          ls_sa_ao    TYPE ty_sa_ao,
          lt_sa_af    TYPE STANDARD TABLE OF ty_sa_ao,
          lt_sa_jsto  TYPE SORTED TABLE OF jsto WITH UNIQUE KEY objnr,
          ls_sa_jsto  TYPE jsto,
          lt_sa_jest  TYPE SORTED TABLE OF jest WITH NON-UNIQUE KEY objnr,
          ls_sa_jest  TYPE jest,
          lt_sa_tj02  TYPE SORTED TABLE OF tj02 WITH UNIQUE KEY istat,
          ls_sa_tj02  TYPE tj02,
          lt_sa_tj02t TYPE SORTED TABLE OF tj02t WITH UNIQUE KEY istat spras,
          ls_sa_tj02t TYPE tj02t,
          lt_sa_tj04  TYPE SORTED TABLE OF tj04 WITH UNIQUE KEY obtyp istat,
          ls_sa_tj04  TYPE tj04,
          lt_sa_st    TYPE STANDARD TABLE OF ty_sa_st,
          ls_sa_st    TYPE ty_sa_st,
          lv_sa_linep TYPE tj04-linep.
    FIELD-SYMBOLS <ls_sa_a> TYPE zstr_shop_auf.
    FIELD-SYMBOLS: <ls_sa_f> LIKE LINE OF it_filter_select_options,
                   <ls_sa_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_sa_f>.
      LOOP AT <ls_sa_f>-select_options ASSIGNING <ls_sa_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_sa_f>-property ).
          WHEN 'WERKS'. lv_sa_werks = <ls_sa_o>-low.
          WHEN 'DATUM'. lv_sa_datum = <ls_sa_o>-low.
          WHEN 'TYP'. lv_sa_typ = <ls_sa_o>-low.
          WHEN 'AVO'. lv_sa_avo = to_upper( <ls_sa_o>-low ).
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.
*   PPD-Verzug (Typ VZ), 2026-11-02: wie ZC22, Eckendtermin vor dem Stichtag ohne Untergrenze
*   Auftragsvorrat (Typ VR), 2026-11-09: dieselbe Abfrage, aber alle offenen Auftraege ohne Eckendtermin-
*   Grenze; die Buckets (Tag, KW, 1/2/3 Monate, total) rechnet das Cockpit (Mail Fabio Palma 09.11.)
    IF lv_sa_typ = 'VZ' OR lv_sa_typ = 'VR'.
      lv_sa_bis = sy-datum - 7.
      lv_sa_max = 0.
      IF lv_sa_werks IS INITIAL OR lv_sa_datum IS INITIAL OR lv_sa_datum < lv_sa_bis.
        lv_sa_max = 1.
      ENDIF.
      lv_sa_bis = sy-datum + 1.
      IF lv_sa_datum > lv_sa_bis.
        lv_sa_max = 1.
      ENDIF.
      IF lv_sa_max = 1.
        lv_sa_msg = 'ShopAufSet Typ VZ braucht Werks und Datum (Stichtag JJJJMMTT, hoechstens 7 Tage zurueck).'.
        RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
          EXPORTING
            textid  = /iwbep/cx_mgw_busi_exception=>business_error
            message = lv_sa_msg.
      ENDIF.
*     Grenze fuer den Eckendtermin: VZ = Stichtag (exklusiv), VR = keine (alle offenen)
      DATA lv_sa_grenze TYPE sy-datum.
      lv_sa_grenze = lv_sa_datum.
      IF lv_sa_typ = 'VR'.
        lv_sa_grenze = '99991231'.
      ENDIF.
*     Fertigungsauftraege: erste offene Position je Auftrag (ZC22: ELIKZ und DNREL leer), Menge PSMNG
      SELECT k~aufnr p~posnr k~gltrp k~dispo p~matnr p~psmng p~meins
        FROM afko AS k INNER JOIN afpo AS p ON p~aufnr = k~aufnr
        INTO TABLE lt_sa_vz UP TO 100001 ROWS
        WHERE p~dwerk = lv_sa_werks
          AND k~gltrp < lv_sa_grenze
          AND p~elikz = space
          AND p~dnrel = space.
      SORT lt_sa_vz BY aufnr posnr.
      DELETE ADJACENT DUPLICATES FROM lt_sa_vz COMPARING aufnr.
*     Planauftraege wie ZC22 FILL_IAFPO_FROM_PLAF: umsetzbar (UMSKZ), Eigenfertigung (BESKZ <> F), Menge GSMNG
      SELECT * FROM plaf INTO TABLE lt_sa_plaf UP TO 100001 ROWS
        WHERE plwrk = lv_sa_werks
          AND pedtr < lv_sa_grenze
          AND umskz = 'X'
          AND beskz <> 'F'.
      IF lines( lt_sa_vz ) > 100000 OR lines( lt_sa_plaf ) > 100000.
        lv_sa_msg = 'ShopAufSet Typ VZ: mehr als 100000 Auftraege, Abbruch statt Kappung.'.
        RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
          EXPORTING
            textid  = /iwbep/cx_mgw_busi_exception=>business_error
            message = lv_sa_msg.
      ENDIF.
      LOOP AT lt_sa_vz INTO ls_sa_vz.
        CLEAR ls_sa_out.
        ls_sa_out-werks = lv_sa_werks.
        ls_sa_out-aufnr = ls_sa_vz-aufnr.
        ls_sa_out-typ   = 'VF'.
        ls_sa_out-matnr = ls_sa_vz-matnr.
        ls_sa_out-dispo = ls_sa_vz-dispo.
        ls_sa_out-datum = ls_sa_vz-gltrp.
        ls_sa_out-menge = ls_sa_vz-psmng.
        ls_sa_out-meins = ls_sa_vz-meins.
        APPEND ls_sa_out TO lt_sa_out.
      ENDLOOP.
      LOOP AT lt_sa_plaf INTO ls_sa_plaf.
        CLEAR ls_sa_out.
        ls_sa_out-werks = ls_sa_plaf-plwrk.
        ls_sa_out-aufnr = ls_sa_plaf-plnum.
        ls_sa_out-typ   = 'VP'.
        ls_sa_out-matnr = ls_sa_plaf-matnr.
        ls_sa_out-dispo = ls_sa_plaf-dispo.
        ls_sa_out-datum = ls_sa_plaf-pedtr.
        ls_sa_out-menge = ls_sa_plaf-gsmng.
        ls_sa_out-meins = ls_sa_plaf-meins.
        APPEND ls_sa_out TO lt_sa_out.
      ENDLOOP.
      SORT lt_sa_out BY datum aufnr.
      IF is_paging-skip > 0.
        DELETE lt_sa_out TO is_paging-skip.
      ENDIF.
      IF is_paging-top > 0.
        lv_sa_max = is_paging-top + 1.
        DELETE lt_sa_out FROM lv_sa_max.
      ENDIF.
*     ZC22-Layoutfelder (PLAN_LAYOUTFILTER_2026-11-13), nur fuer Fertigungsauftraege der ausgegebenen Seite:
*     Sttxt = ZC22 FORM status_lang (Sprache D fest, das Gateway laeuft nicht sicher deutsch), immer;
*     Arbpl/Vornr = Z_MD04_NEXT_OPERATION wie ZC22 FORM vorgangsdaten, nur mit Filter Avo eq 'X' (teuer).
      CLEAR lt_sa_af.
      LOOP AT lt_sa_out ASSIGNING <ls_sa_a> WHERE typ = 'VF'.
        ls_sa_ao-aufnr = <ls_sa_a>-aufnr.
        APPEND ls_sa_ao TO lt_sa_af.
      ENDLOOP.
      IF lt_sa_af IS NOT INITIAL.
        SELECT aufnr objnr FROM aufk INTO TABLE lt_sa_ao
          FOR ALL ENTRIES IN lt_sa_af WHERE aufnr = lt_sa_af-aufnr.
        IF lt_sa_ao IS NOT INITIAL.
          SELECT * FROM jsto INTO TABLE lt_sa_jsto
            FOR ALL ENTRIES IN lt_sa_ao WHERE objnr = lt_sa_ao-objnr.
          SELECT * FROM jest INTO TABLE lt_sa_jest
            FOR ALL ENTRIES IN lt_sa_ao
            WHERE objnr = lt_sa_ao-objnr AND inact = space AND stat LIKE 'I%'.
        ENDIF.
        SELECT * FROM tj02 INTO TABLE lt_sa_tj02 WHERE istat LIKE 'I%'.
        SELECT * FROM tj02t INTO TABLE lt_sa_tj02t WHERE istat LIKE 'I%' AND spras = 'D'.
        SELECT * FROM tj04 INTO TABLE lt_sa_tj04 WHERE istat LIKE 'I%'.
      ENDIF.
      LOOP AT lt_sa_out ASSIGNING <ls_sa_a> WHERE typ = 'VF'.
        READ TABLE lt_sa_ao INTO ls_sa_ao WITH TABLE KEY aufnr = <ls_sa_a>-aufnr.
        IF sy-subrc = 0.
          CLEAR: lt_sa_st, ls_sa_jsto.
          READ TABLE lt_sa_jsto INTO ls_sa_jsto WITH TABLE KEY objnr = ls_sa_ao-objnr.
          LOOP AT lt_sa_jest INTO ls_sa_jest WHERE objnr = ls_sa_ao-objnr.
            CLEAR ls_sa_st.
            READ TABLE lt_sa_tj02 INTO ls_sa_tj02 WITH TABLE KEY istat = ls_sa_jest-stat.
            IF sy-subrc = 0 AND ls_sa_tj02-nodis IS NOT INITIAL.
              CONTINUE.
            ENDIF.
            READ TABLE lt_sa_tj02t INTO ls_sa_tj02t WITH TABLE KEY istat = ls_sa_jest-stat spras = 'D'.
            IF sy-subrc = 0.
              ls_sa_st-txt04 = ls_sa_tj02t-txt04.
            ENDIF.
            READ TABLE lt_sa_tj04 INTO ls_sa_tj04 WITH TABLE KEY obtyp = ls_sa_jsto-obtyp istat = ls_sa_jest-stat.
            IF sy-subrc = 0.
              ls_sa_st-linep = ls_sa_tj04-linep.
              ls_sa_st-statp = ls_sa_tj04-statp.
            ENDIF.
            IF ls_sa_st-linep IS INITIAL.
              ls_sa_st-linep = '99'.
            ENDIF.
            IF ls_sa_st-statp IS INITIAL.
              ls_sa_st-statp = '99'.
            ENDIF.
            APPEND ls_sa_st TO lt_sa_st.
          ENDLOOP.
          SORT lt_sa_st BY linep statp txt04.
          CLEAR lv_sa_linep.
          LOOP AT lt_sa_st INTO ls_sa_st WHERE linep NE '99'.
            IF lv_sa_linep = ls_sa_st-linep.
              DELETE lt_sa_st INDEX sy-tabix.
            ELSE.
              lv_sa_linep = ls_sa_st-linep.
            ENDIF.
          ENDLOOP.
          LOOP AT lt_sa_st INTO ls_sa_st.
            IF <ls_sa_a>-sttxt IS INITIAL.
              <ls_sa_a>-sttxt = ls_sa_st-txt04.
            ELSE.
              CONCATENATE <ls_sa_a>-sttxt ls_sa_st-txt04 INTO <ls_sa_a>-sttxt SEPARATED BY space.
            ENDIF.
          ENDLOOP.
        ENDIF.
        IF lv_sa_avo = 'X'.
          CALL FUNCTION 'Z_MD04_NEXT_OPERATION'
            EXPORTING
              i_aufnr = <ls_sa_a>-aufnr
            IMPORTING
              e_vornr = <ls_sa_a>-vornr
              e_arbpl = <ls_sa_a>-arbpl.
          <ls_sa_a>-avo = 'X'.
        ENDIF.
      ENDLOOP.
      copy_data_to_ref( EXPORTING is_data = lt_sa_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.
    lv_sa_bis = sy-datum - 60.
    lv_sa_max = 0.
    IF lv_sa_werks IS INITIAL OR lv_sa_datum IS INITIAL OR lv_sa_datum < lv_sa_bis.
      lv_sa_max = 1.
    ENDIF.
    lv_sa_bis = sy-datum + 120.
    IF lv_sa_datum > lv_sa_bis.
      lv_sa_max = 1.
    ENDIF.
    IF lv_sa_max = 1.
      copy_data_to_ref( EXPORTING is_data = lt_sa_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.
    lv_sa_bis = lv_sa_datum + 60.

*   Planauftraege Eigenfertigung (wie ZM_OFFENE_FAUF: BESKZ <> 'F'), Eckendtermin PEDTR
    SELECT * FROM plaf INTO TABLE lt_sa_plaf UP TO 20000 ROWS
      WHERE plwrk = lv_sa_werks
        AND pedtr BETWEEN lv_sa_datum AND lv_sa_bis
        AND beskz <> 'F'.
    LOOP AT lt_sa_plaf INTO ls_sa_plaf.
      CLEAR ls_sa_out.
      ls_sa_out-werks = ls_sa_plaf-plwrk.
      ls_sa_out-aufnr = ls_sa_plaf-plnum.
      ls_sa_out-typ   = 'PA'.
      ls_sa_out-matnr = ls_sa_plaf-matnr.
      ls_sa_out-dispo = ls_sa_plaf-dispo.
      ls_sa_out-datum = ls_sa_plaf-pedtr.
      ls_sa_out-menge = ls_sa_plaf-gsmng.
      ls_sa_out-meins = ls_sa_plaf-meins.
      APPEND ls_sa_out TO lt_sa_out.
    ENDLOOP.

*   Fertigungsauftraege offen (ohne Endlieferung, nicht geloescht), Eckendtermin GLTRP
    SELECT k~aufnr k~gltrp k~dispo p~matnr p~psmng p~wemng p~meins
      FROM afko AS k INNER JOIN afpo AS p ON p~aufnr = k~aufnr
      INTO TABLE lt_sa_fa UP TO 20000 ROWS
      WHERE p~dwerk = lv_sa_werks
        AND k~gltrp BETWEEN lv_sa_datum AND lv_sa_bis
        AND p~elikz = space
        AND p~dnrel = space.
    LOOP AT lt_sa_fa INTO ls_sa_fa.
      CHECK ls_sa_fa-psmng > ls_sa_fa-wemng.
      CLEAR ls_sa_out.
      ls_sa_out-werks = lv_sa_werks.
      ls_sa_out-aufnr = ls_sa_fa-aufnr.
      ls_sa_out-typ   = 'FE'.
      ls_sa_out-matnr = ls_sa_fa-matnr.
      ls_sa_out-dispo = ls_sa_fa-dispo.
      ls_sa_out-datum = ls_sa_fa-gltrp.
      ls_sa_out-menge = ls_sa_fa-psmng - ls_sa_fa-wemng.
      ls_sa_out-meins = ls_sa_fa-meins.
      APPEND ls_sa_out TO lt_sa_out.
    ENDLOOP.

    SORT lt_sa_out BY datum aufnr.
    IF is_paging-skip > 0.
      DELETE lt_sa_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_sa_max = is_paging-top + 1.
      DELETE lt_sa_out FROM lv_sa_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_sa_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Shopfloor Welle 2: Nenner Materialverfuegbarkeit (Fabio 24.11.), saptasks/shopfloor_sap/PLAN_WELLE2_2026-11-25.md Abschnitt 11
  IF iv_entity_set_name = 'ShopMatBezugSet'.
    DATA: lt_mb_out TYPE STANDARD TABLE OF zstr_shop_matbez,
          ls_mb_out TYPE zstr_shop_matbez,
          lv_mb_werks TYPE werks_d, lv_mb_von TYPE d, lv_mb_bis TYPE d,
          lv_mb_anz TYPE i, lv_mb_zei TYPE i.
    FIELD-SYMBOLS: <ls_mb_f> LIKE LINE OF it_filter_select_options,
                   <ls_mb_o> TYPE /iwbep/s_cod_select_option.
    LOOP AT it_filter_select_options ASSIGNING <ls_mb_f>.
      LOOP AT <ls_mb_f>-select_options ASSIGNING <ls_mb_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_mb_f>-property ).
          WHEN 'WERKS'. lv_mb_werks = <ls_mb_o>-low.
          WHEN 'VON'.   lv_mb_von   = <ls_mb_o>-low.
          WHEN 'BIS'.   lv_mb_bis   = <ls_mb_o>-low.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.
*   Schutz: alle drei Pflicht, Bis >= Von, hoechstens 62 Tage (Last; eine KW braucht 6)
    IF lv_mb_werks IS INITIAL OR lv_mb_von IS INITIAL OR lv_mb_bis IS INITIAL
       OR lv_mb_bis < lv_mb_von OR lv_mb_bis - lv_mb_von > 62.
      copy_data_to_ref( EXPORTING is_data = lt_mb_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.
    SELECT COUNT( DISTINCT matnr ) FROM matdoc INTO lv_mb_anz
      WHERE werks = lv_mb_werks AND budat BETWEEN lv_mb_von AND lv_mb_bis
        AND ( bwart = '201' OR bwart = '261' ).
    SELECT COUNT( * ) FROM matdoc INTO lv_mb_zei
      WHERE werks = lv_mb_werks AND budat BETWEEN lv_mb_von AND lv_mb_bis
        AND ( bwart = '201' OR bwart = '261' ).
    ls_mb_out-werks = lv_mb_werks. ls_mb_out-von = lv_mb_von. ls_mb_out-bis = lv_mb_bis.
    ls_mb_out-anzahl = lv_mb_anz.  ls_mb_out-zeilen = lv_mb_zei.
    APPEND ls_mb_out TO lt_mb_out.
    copy_data_to_ref( EXPORTING is_data = lt_mb_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Shopfloor Welle 2: VF/WE-Termine und Auftragsdaten je Kundenauftragsposition (Fabio 24.11. Punkt 7, 26.11. Punkt 9)
* Mit Vbeln: Basis VBAP (alle Positionen im Werk, auch ohne offenen Bedarf; keine Zeile = Auftrag im Werk unbekannt).
* Ohne Vbeln: Basis VBBE (offener Bedarf im Werk), nur Positionen mit VBAP (VBBE fuehrt auch Lieferungen, VBTYP J).
* Keine fachlichen Ausschluesse: BESKZ (PA), ELIKZ und DNREL (FA) gehen als Felder mit, das Board filtert.
* saptasks/shopfloor_sap/PLAN_WELLE2_2026-11-25.md Abschnitt 11
  IF iv_entity_set_name = 'ShopKdTerminSet'.
    TYPES: BEGIN OF ty_kt_pos,
             vbeln TYPE vbap-vbeln,
             posnr TYPE vbap-posnr,
           END OF ty_kt_pos,
           BEGIN OF ty_kt_vbap,
             vbeln  TYPE vbap-vbeln,
             posnr  TYPE vbap-posnr,
             matnr  TYPE vbap-matnr,
             kwmeng TYPE vbap-kwmeng,
             vrkme  TYPE vbap-vrkme,
             meins  TYPE vbap-meins,
             sobkz  TYPE vbap-sobkz,
           END OF ty_kt_vbap,
           BEGIN OF ty_kt_vbbe,
             vbeln TYPE vbbe-vbeln,
             posnr TYPE vbbe-posnr,
             etenr TYPE vbbe-etenr,
             mbdat TYPE vbbe-mbdat,
             omeng TYPE vbbe-omeng,
           END OF ty_kt_vbbe,
           BEGIN OF ty_kt_vbep,
             vbeln TYPE vbep-vbeln,
             posnr TYPE vbep-posnr,
             etenr TYPE vbep-etenr,
             edatu TYPE vbep-edatu,
             mbdat TYPE vbep-mbdat,
             bmeng TYPE vbep-bmeng,
           END OF ty_kt_vbep,
           BEGIN OF ty_kt_mara,
             matnr TYPE mara-matnr,
             zztyp TYPE mara-zztyp,
           END OF ty_kt_mara,
           BEGIN OF ty_kt_plaf,
             plnum TYPE plaf-plnum,
             kdauf TYPE plaf-kdauf,
             kdpos TYPE plaf-kdpos,
             matnr TYPE plaf-matnr,
             gsmng TYPE plaf-gsmng,
             meins TYPE plaf-meins,
             pedtr TYPE plaf-pedtr,
             webaz TYPE plaf-webaz,
             beskz TYPE plaf-beskz,
           END OF ty_kt_plaf,
           BEGIN OF ty_kt_fa,
             aufnr TYPE afpo-aufnr,
             posnr TYPE afpo-posnr,
             kdauf TYPE afpo-kdauf,
             kdpos TYPE afpo-kdpos,
             matnr TYPE afpo-matnr,
             psmng TYPE afpo-psmng,
             wemng TYPE afpo-wemng,
             amein TYPE afpo-amein,
             webaz TYPE afpo-webaz,
             elikz TYPE afpo-elikz,
             dnrel TYPE afpo-dnrel,
             gltrp TYPE afko-gltrp,
           END OF ty_kt_fa.
*   Kunde (Shopfloor B2, Fabio 02.12.): Auftraggeber VBAK-KUNNR und KNA1-NAME1 fuer die KD-Zeile
    TYPES: BEGIN OF ty_kt_kd,
             vbeln TYPE vbak-vbeln,
             kunnr TYPE vbak-kunnr,
             name1 TYPE kna1-name1,
           END OF ty_kt_kd.
    DATA: lt_kt_out    TYPE STANDARD TABLE OF zstr_shop_kdterm,
          ls_kt_out    TYPE zstr_shop_kdterm,
          lv_kt_werks  TYPE werks_d,
          lv_kt_vbeln  TYPE vbeln_va,
          lr_kt_posnr  TYPE RANGE OF vbap-posnr,
          ls_kt_rpos   LIKE LINE OF lr_kt_posnr,
          lv_kt_max    TYPE i,
          lv_kt_msg    TYPE bapi_msg,
          lv_kt_fabkl  TYPE t001w-fabkl,
          lv_kt_fdat   TYPE scal-facdate,
          lv_kt_datum  TYPE d,
          lv_kt_menge  TYPE vbbe-omeng,
          lt_kt_pos    TYPE STANDARD TABLE OF ty_kt_pos,
          ls_kt_pos    TYPE ty_kt_pos,
          lt_kt_vbap   TYPE SORTED TABLE OF ty_kt_vbap WITH UNIQUE KEY vbeln posnr,
          ls_kt_vbap   TYPE ty_kt_vbap,
          lt_kt_vbbe   TYPE SORTED TABLE OF ty_kt_vbbe WITH NON-UNIQUE KEY vbeln posnr etenr,
          ls_kt_vbbe   TYPE ty_kt_vbbe,
          lt_kt_vbep   TYPE SORTED TABLE OF ty_kt_vbep WITH NON-UNIQUE KEY vbeln posnr edatu etenr,
          ls_kt_vbep   TYPE ty_kt_vbep,
          lt_kt_mat    TYPE STANDARD TABLE OF ty_kt_mara,
          lt_kt_mara   TYPE SORTED TABLE OF ty_kt_mara WITH UNIQUE KEY matnr,
          ls_kt_mara   TYPE ty_kt_mara,
          lt_kt_plaf   TYPE SORTED TABLE OF ty_kt_plaf WITH NON-UNIQUE KEY kdauf kdpos plnum,
          ls_kt_plaf   TYPE ty_kt_plaf,
          lt_kt_fa     TYPE SORTED TABLE OF ty_kt_fa WITH NON-UNIQUE KEY kdauf kdpos aufnr posnr,
          ls_kt_fa     TYPE ty_kt_fa.
    DATA: lt_kt_kd     TYPE SORTED TABLE OF ty_kt_kd WITH NON-UNIQUE KEY vbeln,
          ls_kt_kd     TYPE ty_kt_kd.
    FIELD-SYMBOLS: <ls_kt_f> LIKE LINE OF it_filter_select_options,
                   <ls_kt_o> TYPE /iwbep/s_cod_select_option,
                   <ls_kt_a> TYPE zstr_shop_kdterm.

    LOOP AT it_filter_select_options ASSIGNING <ls_kt_f>.
      LOOP AT <ls_kt_f>-select_options ASSIGNING <ls_kt_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_kt_f>-property ).
          WHEN 'WERKS'.
            lv_kt_werks = <ls_kt_o>-low.
          WHEN 'VBELN'.
            CALL FUNCTION 'CONVERSION_EXIT_ALPHA_INPUT'
              EXPORTING input  = <ls_kt_o>-low
              IMPORTING output = lv_kt_vbeln.
          WHEN 'POSNR'.
            ls_kt_rpos-sign   = 'I'.
            ls_kt_rpos-option = 'EQ'.
            ls_kt_rpos-low    = <ls_kt_o>-low.
            APPEND ls_kt_rpos TO lr_kt_posnr.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.
    IF lv_kt_werks IS INITIAL.
      lv_kt_msg = 'ShopKdTerminSet braucht den Filter Werks (optional Vbeln, Posnr).'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_kt_msg.
    ENDIF.

*   Positionen: mit Vbeln aus VBAP, ohne Vbeln aus VBBE des Werks (danach nur die mit VBAP)
    IF lv_kt_vbeln IS INITIAL.
      SELECT vbeln posnr etenr mbdat omeng FROM vbbe INTO TABLE lt_kt_vbbe
        WHERE werks = lv_kt_werks.
      LOOP AT lt_kt_vbbe INTO ls_kt_vbbe.
        ls_kt_pos-vbeln = ls_kt_vbbe-vbeln.
        ls_kt_pos-posnr = ls_kt_vbbe-posnr.
        APPEND ls_kt_pos TO lt_kt_pos.
      ENDLOOP.
      SORT lt_kt_pos BY vbeln posnr.
      DELETE ADJACENT DUPLICATES FROM lt_kt_pos COMPARING vbeln posnr.
      IF lt_kt_pos IS NOT INITIAL.
        SELECT vbeln posnr matnr kwmeng vrkme meins sobkz FROM vbap INTO TABLE lt_kt_vbap
          FOR ALL ENTRIES IN lt_kt_pos
          WHERE vbeln = lt_kt_pos-vbeln AND posnr = lt_kt_pos-posnr.
      ENDIF.
    ELSE.
      SELECT vbeln posnr matnr kwmeng vrkme meins sobkz FROM vbap INTO TABLE lt_kt_vbap
        WHERE vbeln = lv_kt_vbeln AND posnr IN lr_kt_posnr AND werks = lv_kt_werks.
    ENDIF.
    CLEAR lt_kt_pos.
    LOOP AT lt_kt_vbap INTO ls_kt_vbap.
      ls_kt_pos-vbeln = ls_kt_vbap-vbeln.
      ls_kt_pos-posnr = ls_kt_vbap-posnr.
      APPEND ls_kt_pos TO lt_kt_pos.
      ls_kt_mara-matnr = ls_kt_vbap-matnr.
      APPEND ls_kt_mara TO lt_kt_mat.
    ENDLOOP.
    IF lt_kt_pos IS NOT INITIAL.
      IF lv_kt_vbeln IS NOT INITIAL.
        SELECT vbeln posnr etenr mbdat omeng FROM vbbe INTO TABLE lt_kt_vbbe
          FOR ALL ENTRIES IN lt_kt_pos
          WHERE vbeln = lt_kt_pos-vbeln AND posnr = lt_kt_pos-posnr.
      ENDIF.
*     FOR ALL ENTRIES: Schluessel (ETENR, PLNUM, AUFNR/POSNR) in der Feldliste, sonst fallen gleiche Zeilen weg
      SELECT vbeln posnr etenr edatu mbdat bmeng FROM vbep INTO TABLE lt_kt_vbep
        FOR ALL ENTRIES IN lt_kt_pos
        WHERE vbeln = lt_kt_pos-vbeln AND posnr = lt_kt_pos-posnr AND bmeng > 0.
      SELECT plnum kdauf kdpos matnr gsmng meins pedtr webaz beskz FROM plaf INTO TABLE lt_kt_plaf
        FOR ALL ENTRIES IN lt_kt_pos
        WHERE kdauf = lt_kt_pos-vbeln AND kdpos = lt_kt_pos-posnr AND plwrk = lv_kt_werks.
      SELECT p~aufnr p~posnr p~kdauf p~kdpos p~matnr p~psmng p~wemng p~amein p~webaz p~elikz p~dnrel k~gltrp
        FROM afpo AS p INNER JOIN afko AS k ON k~aufnr = p~aufnr
        INTO TABLE lt_kt_fa
        FOR ALL ENTRIES IN lt_kt_pos
        WHERE p~kdauf = lt_kt_pos-vbeln AND p~kdpos = lt_kt_pos-posnr AND p~dwerk = lv_kt_werks.
      SORT lt_kt_mat BY matnr.
      DELETE ADJACENT DUPLICATES FROM lt_kt_mat COMPARING matnr.
      SELECT matnr zztyp FROM mara INTO TABLE lt_kt_mara
        FOR ALL ENTRIES IN lt_kt_mat
        WHERE matnr = lt_kt_mat-matnr.
*     Kunde: Auftraggeber und Name 1 gesammelt je Kundenauftrag (Shopfloor B2)
      SELECT a~vbeln a~kunnr n~name1
        FROM vbak AS a LEFT OUTER JOIN kna1 AS n ON n~kunnr = a~kunnr
        INTO TABLE lt_kt_kd
        FOR ALL ENTRIES IN lt_kt_pos
        WHERE a~vbeln = lt_kt_pos-vbeln.
    ENDIF.

    LOOP AT lt_kt_vbap INTO ls_kt_vbap.
      CLEAR ls_kt_out.
      ls_kt_out-werks  = lv_kt_werks.
      ls_kt_out-vbeln  = ls_kt_vbap-vbeln.
      ls_kt_out-posnr  = ls_kt_vbap-posnr.
      ls_kt_out-typ    = 'KD'.
      ls_kt_out-matnr  = ls_kt_vbap-matnr.
      ls_kt_out-meins  = ls_kt_vbap-meins.
      ls_kt_out-kwmeng = ls_kt_vbap-kwmeng.
      ls_kt_out-vrkme  = ls_kt_vbap-vrkme.
      ls_kt_out-sobkz  = ls_kt_vbap-sobkz.
      READ TABLE lt_kt_mara INTO ls_kt_mara WITH TABLE KEY matnr = ls_kt_vbap-matnr.
      IF sy-subrc = 0.
        ls_kt_out-zztyp = ls_kt_mara-zztyp.
      ENDIF.
      READ TABLE lt_kt_kd INTO ls_kt_kd WITH TABLE KEY vbeln = ls_kt_vbap-vbeln.
      IF sy-subrc = 0.
        ls_kt_out-kunnr = ls_kt_kd-kunnr.
        ls_kt_out-name1 = ls_kt_kd-name1.
      ENDIF.
*     Wunschtermin: erste Einteilung mit offenem Bedarf (OMENG > 0); Menge: Summe OMENG in der Basiseinheit
      CLEAR lv_kt_menge.
      LOOP AT lt_kt_vbbe INTO ls_kt_vbbe WHERE vbeln = ls_kt_vbap-vbeln AND posnr = ls_kt_vbap-posnr.
        IF ls_kt_vbbe-omeng > 0.
          lv_kt_menge = lv_kt_menge + ls_kt_vbbe-omeng.
          IF ls_kt_out-wunsch IS INITIAL.
            ls_kt_out-wunsch = ls_kt_vbbe-mbdat.
          ENDIF.
        ENDIF.
      ENDLOOP.
      ls_kt_out-menge = lv_kt_menge.
*     E1 (Fabio 25.11.): letzte bestaetigte Einteilung nach EDATU, dann ETENR; Bmeng = Summe aller bestaetigten
      CLEAR lv_kt_menge.
      LOOP AT lt_kt_vbep INTO ls_kt_vbep WHERE vbeln = ls_kt_vbap-vbeln AND posnr = ls_kt_vbap-posnr.
        lv_kt_menge = lv_kt_menge + ls_kt_vbep-bmeng.
        ls_kt_out-bereit       = ls_kt_vbep-mbdat.
        ls_kt_out-liefer       = ls_kt_vbep-edatu.
        ls_kt_out-bmeng_letzte = ls_kt_vbep-bmeng.
      ENDLOOP.
      ls_kt_out-bmeng = lv_kt_menge.
      APPEND ls_kt_out TO lt_kt_out.

      LOOP AT lt_kt_plaf INTO ls_kt_plaf WHERE kdauf = ls_kt_vbap-vbeln AND kdpos = ls_kt_vbap-posnr.
        CLEAR ls_kt_out.
        ls_kt_out-werks = lv_kt_werks.
        ls_kt_out-vbeln = ls_kt_vbap-vbeln.
        ls_kt_out-posnr = ls_kt_vbap-posnr.
        ls_kt_out-typ   = 'PA'.
        ls_kt_out-aufnr = ls_kt_plaf-plnum.
        ls_kt_out-matnr = ls_kt_plaf-matnr.
        ls_kt_out-menge = ls_kt_plaf-gsmng.
        ls_kt_out-meins = ls_kt_plaf-meins.
        ls_kt_out-ende  = ls_kt_plaf-pedtr.
        ls_kt_out-webaz = ls_kt_plaf-webaz.
        ls_kt_out-beskz = ls_kt_plaf-beskz.
        APPEND ls_kt_out TO lt_kt_out.
      ENDLOOP.

      LOOP AT lt_kt_fa INTO ls_kt_fa WHERE kdauf = ls_kt_vbap-vbeln AND kdpos = ls_kt_vbap-posnr.
        CLEAR ls_kt_out.
        ls_kt_out-werks = lv_kt_werks.
        ls_kt_out-vbeln = ls_kt_vbap-vbeln.
        ls_kt_out-posnr = ls_kt_vbap-posnr.
        ls_kt_out-typ   = 'FA'.
        ls_kt_out-aufnr = ls_kt_fa-aufnr.
        ls_kt_out-matnr = ls_kt_fa-matnr.
        IF ls_kt_fa-psmng > ls_kt_fa-wemng.
          ls_kt_out-menge = ls_kt_fa-psmng - ls_kt_fa-wemng.
        ENDIF.
        ls_kt_out-meins = ls_kt_fa-amein.
        ls_kt_out-ende  = ls_kt_fa-gltrp.
        ls_kt_out-webaz = ls_kt_fa-webaz.
        ls_kt_out-elikz = ls_kt_fa-elikz.
        ls_kt_out-dnrel = ls_kt_fa-dnrel.
        APPEND ls_kt_out TO lt_kt_out.
      ENDLOOP.
    ENDLOOP.

*   Verfuegbarkeit = Endtermin + WEBAZ Arbeitstage nach Fabrikkalender des Werks (wie MD04); faellt der
*   Endtermin auf einen arbeitsfreien Tag, zaehlt ab dem naechsten Arbeitstag (CORRECT_OPTION '+')
    SELECT SINGLE fabkl FROM t001w INTO lv_kt_fabkl WHERE werks = lv_kt_werks.
    IF lv_kt_fabkl IS NOT INITIAL.
      LOOP AT lt_kt_out ASSIGNING <ls_kt_a> WHERE typ <> 'KD'.
        IF <ls_kt_a>-ende IS INITIAL OR <ls_kt_a>-ende = '00000000'.
          CONTINUE.
        ENDIF.
        lv_kt_datum = <ls_kt_a>-ende.
        CALL FUNCTION 'DATE_CONVERT_TO_FACTORYDATE'
          EXPORTING
            correct_option      = '+'
            date                = lv_kt_datum
            factory_calendar_id = lv_kt_fabkl
          IMPORTING
            factorydate         = lv_kt_fdat
          EXCEPTIONS
            OTHERS              = 1.
        IF sy-subrc <> 0.
          CONTINUE.
        ENDIF.
        lv_kt_fdat = lv_kt_fdat + <ls_kt_a>-webaz.
        CALL FUNCTION 'FACTORYDATE_CONVERT_TO_DATE'
          EXPORTING
            factorydate         = lv_kt_fdat
            factory_calendar_id = lv_kt_fabkl
          IMPORTING
            date                = lv_kt_datum
          EXCEPTIONS
            OTHERS              = 1.
        IF sy-subrc = 0.
          <ls_kt_a>-verfueg = lv_kt_datum.
        ENDIF.
      ENDLOOP.
    ENDIF.

    SORT lt_kt_out BY vbeln posnr typ aufnr.
    IF is_paging-skip > 0.
      DELETE lt_kt_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_kt_max = is_paging-top + 1.
      DELETE lt_kt_out FROM lv_kt_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_kt_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Shopfloor Punkt 8 (Fabio 02.12.): Verrechnung bis morgen. Eine Zeile je Lieferposition.
* Transporte VTTK-STTRG = '1' (Disposition beendet) und STDIS = 'X'; ueber VTTP die Lieferungen, davon LIPS mit FKSTA <> 'C'.
* Wert = VBAP-NETWR * LIPS-LFIMG / VBAP-KWMENG (Referenz LIPS-VGBEL/VGPOS, nur VGTYP C), Belegwaehrung VBAP-WAERK,
* CHF ueber CONVERT_TO_LOCAL_CURRENCY, Kurstyp M, Datum sy-datum. KWMENG 0 oder ohne VBAP: Wert 0. Ohne Kurs: WertChf 0, Kurs 0.
* Kurs = CHF je Einheit Belegwaehrung (Faktoren eingerechnet). Intercompany wird nicht ausgeschlossen (Kunag, das Board filtert).
* Optionale Filter Sttrg/Stdis nur fuer Tests (T76 hat keinen Transport mit STTRG 1): mit Sttrg gilt Stdis nur, wenn auch gefiltert.
* saptasks/shopfloor_sap/VERRECHNUNG_T76_2026-12-02.md
  IF iv_entity_set_name = 'ShopVerrSet'.
    TYPES: BEGIN OF ty_vr_vttk,
             tknum TYPE vttk-tknum,
             sttrg TYPE vttk-sttrg,
             stdis TYPE vttk-stdis,
             dtdis TYPE vttk-dtdis,
           END OF ty_vr_vttk,
           BEGIN OF ty_vr_vttp,
             tknum TYPE vttp-tknum,
             vbeln TYPE vttp-vbeln,
           END OF ty_vr_vttp,
           BEGIN OF ty_vr_dlv,
             vbeln TYPE likp-vbeln,
           END OF ty_vr_dlv,
           BEGIN OF ty_vr_likp,
             vbeln TYPE likp-vbeln,
             kunag TYPE likp-kunag,
             vstel TYPE likp-vstel,
           END OF ty_vr_likp,
           BEGIN OF ty_vr_lips,
             vbeln TYPE lips-vbeln,
             posnr TYPE lips-posnr,
             matnr TYPE lips-matnr,
             lfimg TYPE lips-lfimg,
             vrkme TYPE lips-vrkme,
             vgbel TYPE lips-vgbel,
             vgpos TYPE lips-vgpos,
             vgtyp TYPE lips-vgtyp,
             fksta TYPE lips-fksta,
             uecha TYPE lips-uecha,
             pstyv TYPE lips-pstyv,
           END OF ty_vr_lips,
           BEGIN OF ty_vr_ref,
             vbeln TYPE vbap-vbeln,
             posnr TYPE vbap-posnr,
           END OF ty_vr_ref,
           BEGIN OF ty_vr_vbap,
             vbeln  TYPE vbap-vbeln,
             posnr  TYPE vbap-posnr,
             netwr  TYPE vbap-netwr,
             kwmeng TYPE vbap-kwmeng,
             waerk  TYPE vbap-waerk,
           END OF ty_vr_vbap.
    DATA: lt_vr_out   TYPE STANDARD TABLE OF zstr_shop_verr,
          ls_vr_out   TYPE zstr_shop_verr,
          lr_vr_sttrg TYPE RANGE OF vttk-sttrg,
          ls_vr_sttrg LIKE LINE OF lr_vr_sttrg,
          lr_vr_stdis TYPE RANGE OF vttk-stdis,
          ls_vr_stdis LIKE LINE OF lr_vr_stdis,
          lv_vr_max   TYPE i,
          lt_vr_vttk  TYPE SORTED TABLE OF ty_vr_vttk WITH UNIQUE KEY tknum,
          ls_vr_vttk  TYPE ty_vr_vttk,
          lt_vr_vttp  TYPE STANDARD TABLE OF ty_vr_vttp,
          ls_vr_vttp  TYPE ty_vr_vttp,
          lt_vr_dlv   TYPE STANDARD TABLE OF ty_vr_dlv,
          ls_vr_dlv   TYPE ty_vr_dlv,
          lt_vr_likp  TYPE SORTED TABLE OF ty_vr_likp WITH UNIQUE KEY vbeln,
          ls_vr_likp  TYPE ty_vr_likp,
          lt_vr_lips  TYPE SORTED TABLE OF ty_vr_lips WITH UNIQUE KEY vbeln posnr,
          ls_vr_lips  TYPE ty_vr_lips,
          lt_vr_ref   TYPE STANDARD TABLE OF ty_vr_ref,
          ls_vr_ref   TYPE ty_vr_ref,
          lt_vr_vbap  TYPE SORTED TABLE OF ty_vr_vbap WITH UNIQUE KEY vbeln posnr,
          ls_vr_vbap  TYPE ty_vr_vbap,
          lv_vr_wert  TYPE vbap-netwr,
          lv_vr_chf   TYPE vbap-netwr,
          lv_vr_rate  TYPE tcurr-ukurs,
          lv_vr_ffact TYPE tcurr-ffact,
          lv_vr_tfact TYPE tcurr-tfact,
          lv_vr_kurs  TYPE p LENGTH 16 DECIMALS 6.
    FIELD-SYMBOLS: <ls_vr_f> LIKE LINE OF it_filter_select_options,
                   <ls_vr_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_vr_f>.
      LOOP AT <ls_vr_f>-select_options ASSIGNING <ls_vr_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_vr_f>-property ).
          WHEN 'STTRG'.
            ls_vr_sttrg-sign   = 'I'.
            ls_vr_sttrg-option = 'EQ'.
            ls_vr_sttrg-low    = <ls_vr_o>-low.
            APPEND ls_vr_sttrg TO lr_vr_sttrg.
          WHEN 'STDIS'.
            ls_vr_stdis-sign   = 'I'.
            ls_vr_stdis-option = 'EQ'.
            ls_vr_stdis-low    = <ls_vr_o>-low.
            APPEND ls_vr_stdis TO lr_vr_stdis.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.
*   Standard nach Fabio: Gesamtstatus 1 und Dispositionsstatus X
    IF lr_vr_sttrg IS INITIAL.
      ls_vr_sttrg-sign   = 'I'.
      ls_vr_sttrg-option = 'EQ'.
      ls_vr_sttrg-low    = '1'.
      APPEND ls_vr_sttrg TO lr_vr_sttrg.
      IF lr_vr_stdis IS INITIAL.
        ls_vr_stdis-sign   = 'I'.
        ls_vr_stdis-option = 'EQ'.
        ls_vr_stdis-low    = 'X'.
        APPEND ls_vr_stdis TO lr_vr_stdis.
      ENDIF.
    ENDIF.

    SELECT tknum sttrg stdis dtdis FROM vttk INTO TABLE lt_vr_vttk
      WHERE sttrg IN lr_vr_sttrg
        AND stdis IN lr_vr_stdis.
    IF lt_vr_vttk IS NOT INITIAL.
      SELECT tknum vbeln FROM vttp INTO TABLE lt_vr_vttp
        FOR ALL ENTRIES IN lt_vr_vttk
        WHERE tknum = lt_vr_vttk-tknum.
    ENDIF.
    SORT lt_vr_vttp BY tknum vbeln.
    DELETE ADJACENT DUPLICATES FROM lt_vr_vttp COMPARING tknum vbeln.
    LOOP AT lt_vr_vttp INTO ls_vr_vttp.
      ls_vr_dlv-vbeln = ls_vr_vttp-vbeln.
      APPEND ls_vr_dlv TO lt_vr_dlv.
    ENDLOOP.
    SORT lt_vr_dlv BY vbeln.
    DELETE ADJACENT DUPLICATES FROM lt_vr_dlv COMPARING vbeln.
    IF lt_vr_dlv IS NOT INITIAL.
      SELECT vbeln kunag vstel FROM likp INTO TABLE lt_vr_likp
        FOR ALL ENTRIES IN lt_vr_dlv
        WHERE vbeln = lt_vr_dlv-vbeln.
      SELECT vbeln posnr matnr lfimg vrkme vgbel vgpos vgtyp fksta uecha pstyv
        FROM lips INTO TABLE lt_vr_lips
        FOR ALL ENTRIES IN lt_vr_dlv
        WHERE vbeln = lt_vr_dlv-vbeln
          AND fksta <> 'C'.
    ENDIF.
*   Auftragspositionen nur fuer Vorlage Kundenauftrag (VGTYP C); NLC-Umlagerungen verweisen auf eine Bestellung
    LOOP AT lt_vr_lips INTO ls_vr_lips WHERE vgtyp = 'C'.
      IF ls_vr_lips-vgbel IS NOT INITIAL.
        ls_vr_ref-vbeln = ls_vr_lips-vgbel.
        ls_vr_ref-posnr = ls_vr_lips-vgpos.
        APPEND ls_vr_ref TO lt_vr_ref.
      ENDIF.
    ENDLOOP.
    SORT lt_vr_ref BY vbeln posnr.
    DELETE ADJACENT DUPLICATES FROM lt_vr_ref COMPARING vbeln posnr.
    IF lt_vr_ref IS NOT INITIAL.
      SELECT vbeln posnr netwr kwmeng waerk FROM vbap INTO TABLE lt_vr_vbap
        FOR ALL ENTRIES IN lt_vr_ref
        WHERE vbeln = lt_vr_ref-vbeln
          AND posnr = lt_vr_ref-posnr.
    ENDIF.

    LOOP AT lt_vr_vttp INTO ls_vr_vttp.
      CLEAR: ls_vr_vttk, ls_vr_likp.
      READ TABLE lt_vr_vttk INTO ls_vr_vttk WITH TABLE KEY tknum = ls_vr_vttp-tknum.
      READ TABLE lt_vr_likp INTO ls_vr_likp WITH TABLE KEY vbeln = ls_vr_vttp-vbeln.
      LOOP AT lt_vr_lips INTO ls_vr_lips WHERE vbeln = ls_vr_vttp-vbeln.
        CLEAR: ls_vr_out, ls_vr_vbap, lv_vr_wert, lv_vr_chf, lv_vr_kurs.
        ls_vr_out-tknum = ls_vr_vttp-tknum.
        ls_vr_out-vbeln = ls_vr_lips-vbeln.
        ls_vr_out-posnr = ls_vr_lips-posnr.
        ls_vr_out-kunag = ls_vr_likp-kunag.
        ls_vr_out-vstel = ls_vr_likp-vstel.
        ls_vr_out-vgbel = ls_vr_lips-vgbel.
        ls_vr_out-vgpos = ls_vr_lips-vgpos.
        ls_vr_out-matnr = ls_vr_lips-matnr.
        ls_vr_out-lfimg = ls_vr_lips-lfimg.
        ls_vr_out-vrkme = ls_vr_lips-vrkme.
        ls_vr_out-fksta = ls_vr_lips-fksta.
        ls_vr_out-uecha = ls_vr_lips-uecha.
        ls_vr_out-pstyv = ls_vr_lips-pstyv.
        ls_vr_out-sttrg = ls_vr_vttk-sttrg.
        ls_vr_out-stdis = ls_vr_vttk-stdis.
        IF ls_vr_vttk-dtdis IS NOT INITIAL.
          ls_vr_out-dtdis = ls_vr_vttk-dtdis.
        ENDIF.
        IF ls_vr_lips-vgtyp = 'C'.
          READ TABLE lt_vr_vbap INTO ls_vr_vbap
            WITH TABLE KEY vbeln = ls_vr_lips-vgbel posnr = ls_vr_lips-vgpos.
          IF sy-subrc <> 0.
            CLEAR ls_vr_vbap.
          ENDIF.
        ENDIF.
        ls_vr_out-netwr  = ls_vr_vbap-netwr.
        ls_vr_out-kwmeng = ls_vr_vbap-kwmeng.
        ls_vr_out-waerk  = ls_vr_vbap-waerk.
        IF ls_vr_vbap-kwmeng <> 0.
          lv_vr_wert = ls_vr_vbap-netwr * ls_vr_lips-lfimg / ls_vr_vbap-kwmeng.
        ENDIF.
        ls_vr_out-wert = lv_vr_wert.
        IF ls_vr_vbap-waerk = 'CHF'.
          ls_vr_out-wert_chf = lv_vr_wert.
          ls_vr_out-kurs     = 1.
        ELSEIF ls_vr_vbap-waerk IS NOT INITIAL.
          CLEAR: lv_vr_rate, lv_vr_ffact, lv_vr_tfact.
          CALL FUNCTION 'CONVERT_TO_LOCAL_CURRENCY'
            EXPORTING
              date             = sy-datum
              foreign_amount   = lv_vr_wert
              foreign_currency = ls_vr_vbap-waerk
              local_currency   = 'CHF'
              type_of_rate     = 'M'
            IMPORTING
              exchange_rate    = lv_vr_rate
              foreign_factor   = lv_vr_ffact
              local_amount     = lv_vr_chf
              local_factor     = lv_vr_tfact
            EXCEPTIONS
              OTHERS           = 1.
          IF sy-subrc = 0.
            IF lv_vr_ffact = 0.
              lv_vr_ffact = 1.
            ENDIF.
            IF lv_vr_tfact = 0.
              lv_vr_tfact = 1.
            ENDIF.
            IF lv_vr_rate > 0.
              lv_vr_kurs = lv_vr_rate * lv_vr_tfact / lv_vr_ffact.
            ELSEIF lv_vr_rate < 0.
              lv_vr_kurs = lv_vr_tfact / ( abs( lv_vr_rate ) * lv_vr_ffact ).
            ENDIF.
            ls_vr_out-wert_chf = lv_vr_chf.
            ls_vr_out-kurs     = lv_vr_kurs.
          ENDIF.
        ENDIF.
        APPEND ls_vr_out TO lt_vr_out.
      ENDLOOP.
    ENDLOOP.

    SORT lt_vr_out BY tknum vbeln posnr.
    IF is_paging-skip > 0.
      DELETE lt_vr_out TO is_paging-skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_vr_max = is_paging-top + 1.
      DELETE lt_vr_out FROM lv_vr_max.
    ENDIF.
    copy_data_to_ref( EXPORTING is_data = lt_vr_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* Logistik live Teil C, docs/abap/ZLOG_KAP_ADD.abap
  IF iv_entity_set_name = 'LogKapSet'.
    TYPES: BEGIN OF ty_kp_kako,
             kapid TYPE kapid,
             name  TYPE kapname,
             kapar TYPE kapart,
             begzt TYPE kapbegzt,
             endzt TYPE kapbegzt,
             pause TYPE kapbegzt,
             ngrad TYPE nutzgrad,
             aznor TYPE kapanzahl,
             kalid TYPE cr_wfcid,
           END OF ty_kp_kako,
           BEGIN OF ty_kp_bed,
             kapid    TYPE kapid,
             fstad    TYPE fstad,
             kbearest TYPE cy_kbeares,
             kruerest TYPE cy_krueres,
           END OF ty_kp_bed,
           BEGIN OF ty_kp_ca,
             objid TYPE cr_objid,
             kapid TYPE kapid,
           END OF ty_kp_ca,
           BEGIN OF ty_kp_ap,
             objid TYPE cr_objid,
             arbpl TYPE arbpl,
           END OF ty_kp_ap,
           BEGIN OF ty_kp_int,
             kapid TYPE kapid,
           END OF ty_kp_int.
    DATA: lv_kp_werks TYPE werks_d,
          lv_kp_von   TYPE datum,
          lv_kp_bis   TYPE datum,
          lv_kp_tag   TYPE datum,
          lv_kp_tage  TYPE i VALUE 7,
          lv_kp_i     TYPE i,
          lv_kp_fabkl TYPE fabkl,
          lv_kp_kal   TYPE cr_wfcid,
          lv_kp_ind   TYPE scal-indicator,
          lv_kp_std   TYPE f,
          lt_kp_kako  TYPE STANDARD TABLE OF ty_kp_kako,
          ls_kp_kako  TYPE ty_kp_kako,
          lt_kp_bed   TYPE STANDARD TABLE OF ty_kp_bed,
          ls_kp_bed   TYPE ty_kp_bed,
          lt_kp_ca    TYPE STANDARD TABLE OF ty_kp_ca,
          ls_kp_ca    TYPE ty_kp_ca,
          lt_kp_ap    TYPE SORTED TABLE OF ty_kp_ap WITH UNIQUE KEY objid,
          ls_kp_ap    TYPE ty_kp_ap,
          lt_kp_int   TYPE SORTED TABLE OF ty_kp_int WITH UNIQUE KEY kapid,
          lt_kp_out   TYPE STANDARD TABLE OF zstr_log_kap,
          ls_kp_out   TYPE zstr_log_kap.
    FIELD-SYMBOLS: <ls_kp_out> TYPE zstr_log_kap,
                   <ls_kp_f>   LIKE LINE OF it_filter_select_options,
                   <ls_kp_o>   TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_kp_f>.
      LOOP AT <ls_kp_f>-select_options ASSIGNING <ls_kp_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_kp_f>-property ).
          WHEN 'WERKS'. lv_kp_werks = <ls_kp_o>-low.
          WHEN 'DATUM'. lv_kp_von   = <ls_kp_o>-low.
          WHEN 'TAGE'.  lv_kp_tage  = <ls_kp_o>-low.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Ohne Werk und gueltiges Datum kein Datenbankzugriff (Schutz fuer P76).
    lv_kp_tag = sy-datum - 30.
    lv_kp_bis = sy-datum + 60.
    IF lv_kp_werks IS INITIAL OR lv_kp_von IS INITIAL OR lv_kp_von < lv_kp_tag OR lv_kp_von > lv_kp_bis.
      copy_data_to_ref( EXPORTING is_data = lt_kp_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.
    IF lv_kp_tage < 1 OR lv_kp_tage > 14.
      lv_kp_tage = 7.
    ENDIF.
    lv_kp_bis = lv_kp_von + lv_kp_tage - 1.

    SELECT kapid name kapar begzt endzt pause ngrad aznor kalid FROM kako
      INTO CORRESPONDING FIELDS OF TABLE lt_kp_kako UP TO 200 ROWS
      WHERE werks = lv_kp_werks.
    IF lt_kp_kako IS INITIAL.
      copy_data_to_ref( EXPORTING is_data = lt_kp_out CHANGING cr_data = er_entityset ).
      RETURN.
    ENDIF.
    SELECT SINGLE fabkl FROM t001w INTO lv_kp_fabkl WHERE werks = lv_kp_werks.

*   Kapazitaeten mit Intervallen (KAPA): Standardangebot gilt dort nicht.
    SELECT kapid FROM kapa INTO TABLE lt_kp_int
      FOR ALL ENTRIES IN lt_kp_kako
      WHERE kapid = lt_kp_kako-kapid.

*   Bedarf ueber den Index KAPID, Rest Bearbeiten + Ruesten im Fenster.
    SELECT kapid fstad kbearest kruerest FROM kbed
      INTO CORRESPONDING FIELDS OF TABLE lt_kp_bed UP TO 20000 ROWS
      FOR ALL ENTRIES IN lt_kp_kako
      WHERE kapid = lt_kp_kako-kapid
        AND fstad BETWEEN lv_kp_von AND lv_kp_bis.

*   Arbeitsplaetze je Kapazitaet (Text).
    SELECT objid kapid FROM crca INTO CORRESPONDING FIELDS OF TABLE lt_kp_ca
      FOR ALL ENTRIES IN lt_kp_kako
      WHERE objty = 'A' AND kapid = lt_kp_kako-kapid.
    IF lt_kp_ca IS NOT INITIAL.
      SELECT objid arbpl FROM crhd INTO CORRESPONDING FIELDS OF TABLE lt_kp_ap
        FOR ALL ENTRIES IN lt_kp_ca
        WHERE objty = 'A' AND objid = lt_kp_ca-objid.
    ENDIF.

*   Nur Kapazitaeten mit Bedarf im Fenster ausgeben.
    LOOP AT lt_kp_kako INTO ls_kp_kako.
      READ TABLE lt_kp_bed TRANSPORTING NO FIELDS WITH KEY kapid = ls_kp_kako-kapid.
      CHECK sy-subrc = 0.
      lv_kp_kal = ls_kp_kako-kalid.
      IF lv_kp_kal IS INITIAL.
        lv_kp_kal = lv_kp_fabkl.
      ENDIF.
      CLEAR ls_kp_out.
      ls_kp_out-werks   = lv_kp_werks.
      ls_kp_out-datum   = lv_kp_von.
      ls_kp_out-tage    = lv_kp_tage.
      ls_kp_out-kapid   = ls_kp_kako-kapid.
      ls_kp_out-kapname = ls_kp_kako-name.
      ls_kp_out-kapar   = ls_kp_kako-kapar.
      LOOP AT lt_kp_ca INTO ls_kp_ca WHERE kapid = ls_kp_kako-kapid.
        READ TABLE lt_kp_ap INTO ls_kp_ap WITH TABLE KEY objid = ls_kp_ca-objid.
        IF sy-subrc = 0 AND strlen( ls_kp_out-arbpl ) < 70.
          CONCATENATE ls_kp_out-arbpl ls_kp_ap-arbpl INTO ls_kp_out-arbpl SEPARATED BY space.
        ENDIF.
      ENDLOOP.
      CONDENSE ls_kp_out-arbpl.
      READ TABLE lt_kp_int TRANSPORTING NO FIELDS WITH TABLE KEY kapid = ls_kp_kako-kapid.
      IF sy-subrc = 0.
        ls_kp_out-kein_standard = 'X'.
      ENDIF.
      DO lv_kp_tage TIMES.
        lv_kp_i = sy-index - 1.
        lv_kp_tag = lv_kp_von + lv_kp_i.
        ls_kp_out-tag = lv_kp_tag.
        CLEAR: ls_kp_out-bedarf_h, ls_kp_out-angebot_h, ls_kp_out-vorgaenge.
        LOOP AT lt_kp_bed INTO ls_kp_bed WHERE kapid = ls_kp_kako-kapid AND fstad = lv_kp_tag.
          ls_kp_out-bedarf_h  = ls_kp_out-bedarf_h + ls_kp_bed-kbearest + ls_kp_bed-kruerest.
          ls_kp_out-vorgaenge = ls_kp_out-vorgaenge + 1.
        ENDLOOP.
        IF ls_kp_out-kein_standard IS INITIAL AND lv_kp_kal IS NOT INITIAL.
          CLEAR lv_kp_ind.
          CALL FUNCTION 'DATE_CONVERT_TO_FACTORYDATE'
            EXPORTING
              date                 = lv_kp_tag
              factory_calendar_id  = lv_kp_kal
              correct_option       = '+'
            IMPORTING
              workingday_indicator = lv_kp_ind
            EXCEPTIONS
              OTHERS               = 1.
          IF sy-subrc = 0 AND lv_kp_ind IS INITIAL.
            lv_kp_std = ( ls_kp_kako-endzt - ls_kp_kako-begzt - ls_kp_kako-pause ) / 3600.
            ls_kp_out-angebot_h = lv_kp_std * ls_kp_kako-ngrad / 100 * ls_kp_kako-aznor.
          ENDIF.
        ENDIF.
        APPEND ls_kp_out TO lt_kp_out.
      ENDDO.
    ENDLOOP.

    SORT lt_kp_out BY kapid tag.
    copy_data_to_ref( EXPORTING is_data = lt_kp_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

  IF iv_entity_set_name = 'LogTaSet'
  OR iv_entity_set_name = 'LogLiefSet'
  OR iv_entity_set_name = 'LogRueckSet'.

    TYPES: BEGIN OF ty_lg_ta_key,
             lgnum TYPE lgnum,
             tanum TYPE tanum,
           END OF ty_lg_ta_key,
           BEGIN OF ty_lg_ta_kopf,
             lgnum TYPE lgnum,
             tanum TYPE tanum,
             bwlvs TYPE bwlvs,
             bdatu TYPE ltak_bdatu,
             bzeit TYPE ltak_bzeit,
             vbeln TYPE vbeln,
             bname TYPE lvs_bname,
           END OF ty_lg_ta_kopf,
           BEGIN OF ty_lg_ta_pos,
             lgnum TYPE lgnum,
             tanum TYPE tanum,
             tapos TYPE tapos,
             matnr TYPE matnr,
             werks TYPE werks_d,
             vltyp TYPE ltap_vltyp,
             vlpla TYPE ltap_vlpla,
             nltyp TYPE ltap_nltyp,
             nlpla TYPE ltap_nlpla,
             nsolm TYPE ltap_nsolm,
             meins TYPE meins,
             pquit TYPE ltap_pquit,
             qdatu TYPE ltap_qdatu,
             qzeit TYPE ltap_qzeit,
             vbeln TYPE vbeln_vl,
             ename TYPE ltap_ename,
             qname TYPE ltap_qname,
           END OF ty_lg_ta_pos,
           BEGIN OF ty_lg_lf_kopf,
             vbeln TYPE vbeln_vl,
             lfart TYPE lfart,
             vstel TYPE vstel,
             lgnum TYPE lgnum,
             kunnr TYPE kunwe,
             kostk TYPE kostk,
             wbstk TYPE wbstk,
             erzet TYPE erzet,
             wadat TYPE wadak,
             wadat_ist TYPE wadat_ist,
           END OF ty_lg_lf_kopf,
           BEGIN OF ty_lg_lf_pos,
             vbeln TYPE vbeln_vl,
             posnr TYPE posnr_vl,
             kosta TYPE kosta,
           END OF ty_lg_lf_pos,
           BEGIN OF ty_lg_vbfa,
             vbelv TYPE vbeln_von,
             erdat TYPE erdat,
             erzet TYPE erzet,
           END OF ty_lg_vbfa,
           BEGIN OF ty_lg_kunde,
             kunnr TYPE kunnr,
             name1 TYPE name1_gp,
           END OF ty_lg_kunde,
           BEGIN OF ty_lg_ru,
             rueck TYPE co_rueck,
             rmzhl TYPE co_rmzhl,
             aufnr TYPE aufnr,
             vornr TYPE vornr,
             arbid TYPE objektid,
             werks TYPE werks_d,
             ersda TYPE ru_ersda,
             erzet TYPE ru_erzet,
             lmnga TYPE ru_lmnga,
             xmnga TYPE ru_xmnga,
             meinh TYPE ru_vorme,
             aueru TYPE aueru_vs,
             stokz TYPE co_stokz,
           END OF ty_lg_ru,
           BEGIN OF ty_lg_ap,
             objid TYPE cr_objid,
             arbpl TYPE arbpl,
           END OF ty_lg_ap,
           BEGIN OF ty_lg_afko,
             aufnr TYPE aufnr,
             gamng TYPE gamng,
             igmng TYPE co_igmng,
           END OF ty_lg_afko,
           BEGIN OF ty_lg_afpo,
             aufnr TYPE aufnr,
             matnr TYPE co_matnr,
           END OF ty_lg_afpo,
           BEGIN OF ty_lg_aufnr,
             aufnr TYPE aufnr,
           END OF ty_lg_aufnr,
           BEGIN OF ty_lg_arbid,
             arbid TYPE objektid,
           END OF ty_lg_arbid.

    DATA: lv_lg_datum   TYPE datum,
          lv_lg_abzeit  TYPE uzeit VALUE '000000',
          lr_lg_lgnum   TYPE RANGE OF lgnum,
          ls_lg_lgnum   LIKE LINE OF lr_lg_lgnum,
          lr_lg_werks   TYPE RANGE OF werks_d,
          ls_lg_werks   LIKE LINE OF lr_lg_werks,
          lv_lg_frueh   TYPE datum,
          lv_lg_spaet   TYPE datum,
          lt_lg_vbfa    TYPE STANDARD TABLE OF ty_lg_vbfa,
          ls_lg_vbfa    TYPE ty_lg_vbfa,
          lv_lg_skip    TYPE i,
          lv_lg_max     TYPE i,
          lv_lg_zeile   TYPE i,
          lt_lg_ta_out  TYPE STANDARD TABLE OF zstr_log_ta,
          ls_lg_ta_out  TYPE zstr_log_ta,
          lt_lg_ta_keys TYPE STANDARD TABLE OF ty_lg_ta_key,
          lt_lg_ta_kopf TYPE SORTED TABLE OF ty_lg_ta_kopf WITH UNIQUE KEY lgnum tanum,
          ls_lg_ta_kopf TYPE ty_lg_ta_kopf,
          lt_lg_ta_pos  TYPE STANDARD TABLE OF ty_lg_ta_pos,
          ls_lg_ta_pos  TYPE ty_lg_ta_pos,
          lt_lg_lf_out  TYPE STANDARD TABLE OF zstr_log_lief,
          ls_lg_lf_out  TYPE zstr_log_lief,
          lt_lg_lf_kopf TYPE STANDARD TABLE OF ty_lg_lf_kopf,
          ls_lg_lf_kopf TYPE ty_lg_lf_kopf,
          lt_lg_lf_pos  TYPE SORTED TABLE OF ty_lg_lf_pos WITH NON-UNIQUE KEY vbeln,
          ls_lg_lf_pos  TYPE ty_lg_lf_pos,
          lt_lg_kunde   TYPE SORTED TABLE OF ty_lg_kunde WITH UNIQUE KEY kunnr,
          ls_lg_kunde   TYPE ty_lg_kunde,
          lt_lg_ru_out  TYPE STANDARD TABLE OF zstr_log_rueck,
          ls_lg_ru_out  TYPE zstr_log_rueck,
          lt_lg_ru      TYPE STANDARD TABLE OF ty_lg_ru,
          ls_lg_ru      TYPE ty_lg_ru,
          lt_lg_ap      TYPE SORTED TABLE OF ty_lg_ap WITH UNIQUE KEY objid,
          ls_lg_ap      TYPE ty_lg_ap,
          lt_lg_afko    TYPE SORTED TABLE OF ty_lg_afko WITH UNIQUE KEY aufnr,
          ls_lg_afko    TYPE ty_lg_afko,
          lt_lg_afpo    TYPE SORTED TABLE OF ty_lg_afpo WITH NON-UNIQUE KEY aufnr,
          ls_lg_afpo    TYPE ty_lg_afpo,
          lt_lg_aufnr   TYPE STANDARD TABLE OF ty_lg_aufnr,
          lt_lg_arbid   TYPE STANDARD TABLE OF ty_lg_arbid.

    FIELD-SYMBOLS: <ls_lg_filter> LIKE LINE OF it_filter_select_options,
                   <ls_lg_option> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_lg_filter>.
      LOOP AT <ls_lg_filter>-select_options ASSIGNING <ls_lg_option>
           WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_lg_filter>-property ).
          WHEN 'DATUM'.
            lv_lg_datum = <ls_lg_option>-low.
          WHEN 'ABZEIT'.
            lv_lg_abzeit = <ls_lg_option>-low.
          WHEN 'LGNUM'.
            ls_lg_lgnum-sign = 'I'. ls_lg_lgnum-option = 'EQ'. ls_lg_lgnum-low = <ls_lg_option>-low.
            APPEND ls_lg_lgnum TO lr_lg_lgnum.
          WHEN 'WERKS'.
            ls_lg_werks-sign = 'I'. ls_lg_werks-option = 'EQ'. ls_lg_werks-low = <ls_lg_option>-low.
            APPEND ls_lg_werks TO lr_lg_werks.
          WHEN OTHERS.  " bewusst ignoriert statt zu raten
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Ohne gueltiges Datum kein einziger Datenbankzugriff (Schutz fuer P76).
    lv_lg_frueh = sy-datum - 400.
*   LogLiefSet darf bis 14 Tage voraus (Warenausgang nach Termin), weiterhin genau ein Tag.
    lv_lg_spaet = sy-datum.
    IF iv_entity_set_name = 'LogLiefSet'.
      lv_lg_spaet = sy-datum + 14.
    ENDIF.
    IF lv_lg_datum IS INITIAL OR lv_lg_datum > lv_lg_spaet OR lv_lg_datum < lv_lg_frueh.
      CASE iv_entity_set_name.
        WHEN 'LogTaSet'.
          copy_data_to_ref( EXPORTING is_data = lt_lg_ta_out CHANGING cr_data = er_entityset ).
        WHEN 'LogLiefSet'.
          copy_data_to_ref( EXPORTING is_data = lt_lg_lf_out CHANGING cr_data = er_entityset ).
        WHEN OTHERS.
          copy_data_to_ref( EXPORTING is_data = lt_lg_ru_out CHANGING cr_data = er_entityset ).
      ENDCASE.
      RETURN.
    ENDIF.

    CASE iv_entity_set_name.

      WHEN 'LogTaSet'.
*       Transportauftraege, die ab AbZeit angelegt ODER quittiert wurden.
        SELECT lgnum tanum FROM ltak INTO TABLE lt_lg_ta_keys UP TO 5000 ROWS
          WHERE lgnum IN lr_lg_lgnum
            AND bdatu = lv_lg_datum
            AND bzeit >= lv_lg_abzeit.
        SELECT lgnum tanum FROM ltap APPENDING TABLE lt_lg_ta_keys UP TO 5000 ROWS
          WHERE lgnum IN lr_lg_lgnum
            AND qdatu = lv_lg_datum
            AND qzeit >= lv_lg_abzeit.
        SORT lt_lg_ta_keys BY lgnum tanum.
        DELETE ADJACENT DUPLICATES FROM lt_lg_ta_keys COMPARING lgnum tanum.

        IF lt_lg_ta_keys IS NOT INITIAL.
          SELECT lgnum tanum bwlvs bdatu bzeit vbeln bname FROM ltak
            INTO CORRESPONDING FIELDS OF TABLE lt_lg_ta_kopf
            FOR ALL ENTRIES IN lt_lg_ta_keys
            WHERE lgnum = lt_lg_ta_keys-lgnum
              AND tanum = lt_lg_ta_keys-tanum.
          SELECT lgnum tanum tapos matnr werks vltyp vlpla nltyp nlpla nsolm meins
                 pquit qdatu qzeit vbeln ename qname FROM ltap
            INTO CORRESPONDING FIELDS OF TABLE lt_lg_ta_pos
            FOR ALL ENTRIES IN lt_lg_ta_keys
            WHERE lgnum = lt_lg_ta_keys-lgnum
              AND tanum = lt_lg_ta_keys-tanum.
        ENDIF.

        LOOP AT lt_lg_ta_pos INTO ls_lg_ta_pos.
          CLEAR ls_lg_ta_out.
          ls_lg_ta_out-lgnum  = ls_lg_ta_pos-lgnum.
          ls_lg_ta_out-tanum  = ls_lg_ta_pos-tanum.
          ls_lg_ta_out-tapos  = ls_lg_ta_pos-tapos.
          ls_lg_ta_out-datum  = lv_lg_datum.
          ls_lg_ta_out-abzeit = lv_lg_abzeit.
          ls_lg_ta_out-matnr  = ls_lg_ta_pos-matnr.
          ls_lg_ta_out-werks  = ls_lg_ta_pos-werks.
          ls_lg_ta_out-vltyp  = ls_lg_ta_pos-vltyp.
          ls_lg_ta_out-vlpla  = ls_lg_ta_pos-vlpla.
          ls_lg_ta_out-nltyp  = ls_lg_ta_pos-nltyp.
          ls_lg_ta_out-nlpla  = ls_lg_ta_pos-nlpla.
          ls_lg_ta_out-menge  = ls_lg_ta_pos-nsolm.
          ls_lg_ta_out-meins  = ls_lg_ta_pos-meins.
          ls_lg_ta_out-pquit  = ls_lg_ta_pos-pquit.
          ls_lg_ta_out-qdatu  = ls_lg_ta_pos-qdatu.
          ls_lg_ta_out-qzeit  = ls_lg_ta_pos-qzeit.
          ls_lg_ta_out-vbeln  = ls_lg_ta_pos-vbeln.
          ls_lg_ta_out-ename  = ls_lg_ta_pos-ename.
          ls_lg_ta_out-qname  = ls_lg_ta_pos-qname.
          READ TABLE lt_lg_ta_kopf INTO ls_lg_ta_kopf
               WITH TABLE KEY lgnum = ls_lg_ta_pos-lgnum tanum = ls_lg_ta_pos-tanum.
          IF sy-subrc = 0.
            ls_lg_ta_out-bwlvs = ls_lg_ta_kopf-bwlvs.
            ls_lg_ta_out-bdatu = ls_lg_ta_kopf-bdatu.
            ls_lg_ta_out-bzeit = ls_lg_ta_kopf-bzeit.
            ls_lg_ta_out-bname = ls_lg_ta_kopf-bname.
            IF ls_lg_ta_out-vbeln IS INITIAL.
              ls_lg_ta_out-vbeln = ls_lg_ta_kopf-vbeln.
            ENDIF.
          ENDIF.
          APPEND ls_lg_ta_out TO lt_lg_ta_out.
        ENDLOOP.
        SORT lt_lg_ta_out BY lgnum tanum tapos.

        IF is_paging-skip > 0.
          lv_lg_skip = is_paging-skip.
          DELETE lt_lg_ta_out TO lv_lg_skip.
        ENDIF.
        IF is_paging-top > 0.
          lv_lg_max = is_paging-top.
          DESCRIBE TABLE lt_lg_ta_out LINES lv_lg_zeile.
          IF lv_lg_zeile > lv_lg_max.
            lv_lg_max = lv_lg_max + 1.
            DELETE lt_lg_ta_out FROM lv_lg_max.
          ENDIF.
        ENDIF.
        copy_data_to_ref( EXPORTING is_data = lt_lg_ta_out CHANGING cr_data = er_entityset ).

      WHEN 'LogLiefSet'.
*       Lieferungen mit geplantem Warenausgang am Datum, Kommissionierstand je Position.
        SELECT vbeln lfart vstel lgnum kunnr kostk wbstk erzet wadat wadat_ist FROM likp
          INTO CORRESPONDING FIELDS OF TABLE lt_lg_lf_kopf UP TO 2000 ROWS
          WHERE wadat = lv_lg_datum
            AND lgnum IN lr_lg_lgnum.

        IF lt_lg_lf_kopf IS NOT INITIAL.
          SELECT vbeln posnr kosta FROM lips
            INTO CORRESPONDING FIELDS OF TABLE lt_lg_lf_pos
            FOR ALL ENTRIES IN lt_lg_lf_kopf
            WHERE vbeln = lt_lg_lf_kopf-vbeln.
          SELECT kunnr name1 FROM kna1
            INTO CORRESPONDING FIELDS OF TABLE lt_lg_kunde
            FOR ALL ENTRIES IN lt_lg_lf_kopf
            WHERE kunnr = lt_lg_lf_kopf-kunnr.
*         Uhrzeit der Warenbewegung (Folgebeleg Typ R), juengste zuerst.
          SELECT vbelv erdat erzet FROM vbfa
            INTO CORRESPONDING FIELDS OF TABLE lt_lg_vbfa
            FOR ALL ENTRIES IN lt_lg_lf_kopf
            WHERE vbelv = lt_lg_lf_kopf-vbeln
              AND vbtyp_n = 'R'.
          SORT lt_lg_vbfa BY vbelv ASCENDING erdat DESCENDING erzet DESCENDING.
        ENDIF.

        LOOP AT lt_lg_lf_kopf INTO ls_lg_lf_kopf.
          CLEAR ls_lg_lf_out.
          ls_lg_lf_out-vbeln = ls_lg_lf_kopf-vbeln.
          ls_lg_lf_out-datum = lv_lg_datum.
          ls_lg_lf_out-lfart = ls_lg_lf_kopf-lfart.
          ls_lg_lf_out-vstel = ls_lg_lf_kopf-vstel.
          ls_lg_lf_out-lgnum = ls_lg_lf_kopf-lgnum.
          ls_lg_lf_out-kunnr = ls_lg_lf_kopf-kunnr.
          ls_lg_lf_out-kostk = ls_lg_lf_kopf-kostk.
          ls_lg_lf_out-wbstk = ls_lg_lf_kopf-wbstk.
          ls_lg_lf_out-erzet = ls_lg_lf_kopf-erzet.
          ls_lg_lf_out-wadat = ls_lg_lf_kopf-wadat.
          ls_lg_lf_out-wadat_ist = ls_lg_lf_kopf-wadat_ist.
          READ TABLE lt_lg_vbfa INTO ls_lg_vbfa WITH KEY vbelv = ls_lg_lf_kopf-vbeln BINARY SEARCH.
          IF sy-subrc = 0.
            ls_lg_lf_out-wa_zeit = ls_lg_vbfa-erzet.
          ENDIF.
          READ TABLE lt_lg_kunde INTO ls_lg_kunde WITH TABLE KEY kunnr = ls_lg_lf_kopf-kunnr.
          IF sy-subrc = 0.
            ls_lg_lf_out-name1 = ls_lg_kunde-name1.
          ENDIF.
*         Nur kommissionierrelevante Positionen zaehlen (KOSTA nicht leer).
          LOOP AT lt_lg_lf_pos INTO ls_lg_lf_pos WHERE vbeln = ls_lg_lf_kopf-vbeln.
            IF ls_lg_lf_pos-kosta IS INITIAL.
              CONTINUE.
            ENDIF.
            ls_lg_lf_out-pos_ges = ls_lg_lf_out-pos_ges + 1.
            CASE ls_lg_lf_pos-kosta.
              WHEN 'C'.
                ls_lg_lf_out-pos_komm = ls_lg_lf_out-pos_komm + 1.
              WHEN 'B'.
                ls_lg_lf_out-pos_teil = ls_lg_lf_out-pos_teil + 1.
              WHEN OTHERS.
            ENDCASE.
          ENDLOOP.
          APPEND ls_lg_lf_out TO lt_lg_lf_out.
        ENDLOOP.
        SORT lt_lg_lf_out BY vbeln.

        IF is_paging-skip > 0.
          lv_lg_skip = is_paging-skip.
          DELETE lt_lg_lf_out TO lv_lg_skip.
        ENDIF.
        IF is_paging-top > 0.
          lv_lg_max = is_paging-top.
          DESCRIBE TABLE lt_lg_lf_out LINES lv_lg_zeile.
          IF lv_lg_zeile > lv_lg_max.
            lv_lg_max = lv_lg_max + 1.
            DELETE lt_lg_lf_out FROM lv_lg_max.
          ENDIF.
        ENDIF.
        copy_data_to_ref( EXPORTING is_data = lt_lg_lf_out CHANGING cr_data = er_entityset ).

      WHEN OTHERS.  " LogRueckSet
*       Rueckmeldungen ab AbZeit, ohne Personalnummer.
        SELECT rueck rmzhl aufnr vornr arbid werks ersda erzet lmnga xmnga meinh aueru stokz
          FROM afru INTO CORRESPONDING FIELDS OF TABLE lt_lg_ru UP TO 10000 ROWS
          WHERE ersda = lv_lg_datum
            AND erzet >= lv_lg_abzeit
            AND werks IN lr_lg_werks.

        IF lt_lg_ru IS NOT INITIAL.
          LOOP AT lt_lg_ru INTO ls_lg_ru.
            APPEND VALUE ty_lg_aufnr( aufnr = ls_lg_ru-aufnr ) TO lt_lg_aufnr.
            APPEND VALUE ty_lg_arbid( arbid = ls_lg_ru-arbid ) TO lt_lg_arbid.
          ENDLOOP.
          SORT lt_lg_aufnr BY aufnr.
          DELETE ADJACENT DUPLICATES FROM lt_lg_aufnr COMPARING aufnr.
          SORT lt_lg_arbid BY arbid.
          DELETE ADJACENT DUPLICATES FROM lt_lg_arbid COMPARING arbid.

          SELECT objid arbpl FROM crhd INTO CORRESPONDING FIELDS OF TABLE lt_lg_ap
            FOR ALL ENTRIES IN lt_lg_arbid
            WHERE objty = 'A'
              AND objid = lt_lg_arbid-arbid.
          SELECT aufnr gamng igmng FROM afko INTO CORRESPONDING FIELDS OF TABLE lt_lg_afko
            FOR ALL ENTRIES IN lt_lg_aufnr
            WHERE aufnr = lt_lg_aufnr-aufnr.
          SELECT aufnr matnr FROM afpo INTO CORRESPONDING FIELDS OF TABLE lt_lg_afpo
            FOR ALL ENTRIES IN lt_lg_aufnr
            WHERE aufnr = lt_lg_aufnr-aufnr
              AND posnr = '0001'.
        ENDIF.

        LOOP AT lt_lg_ru INTO ls_lg_ru.
          CLEAR ls_lg_ru_out.
          ls_lg_ru_out-rueck  = ls_lg_ru-rueck.
          ls_lg_ru_out-rmzhl  = ls_lg_ru-rmzhl.
          ls_lg_ru_out-datum  = lv_lg_datum.
          ls_lg_ru_out-abzeit = lv_lg_abzeit.
          ls_lg_ru_out-aufnr  = ls_lg_ru-aufnr.
          ls_lg_ru_out-vornr  = ls_lg_ru-vornr.
          ls_lg_ru_out-werks  = ls_lg_ru-werks.
          ls_lg_ru_out-ersda  = ls_lg_ru-ersda.
          ls_lg_ru_out-erzet  = ls_lg_ru-erzet.
          ls_lg_ru_out-lmnga  = ls_lg_ru-lmnga.
          ls_lg_ru_out-xmnga  = ls_lg_ru-xmnga.
          ls_lg_ru_out-meinh  = ls_lg_ru-meinh.
          ls_lg_ru_out-aueru  = ls_lg_ru-aueru.
          ls_lg_ru_out-stokz  = ls_lg_ru-stokz.
          READ TABLE lt_lg_ap INTO ls_lg_ap WITH TABLE KEY objid = ls_lg_ru-arbid.
          IF sy-subrc = 0.
            ls_lg_ru_out-arbpl = ls_lg_ap-arbpl.
          ENDIF.
          READ TABLE lt_lg_afko INTO ls_lg_afko WITH TABLE KEY aufnr = ls_lg_ru-aufnr.
          IF sy-subrc = 0.
            ls_lg_ru_out-gamng = ls_lg_afko-gamng.
            ls_lg_ru_out-igmng = ls_lg_afko-igmng.
          ENDIF.
          READ TABLE lt_lg_afpo INTO ls_lg_afpo WITH KEY aufnr = ls_lg_ru-aufnr.
          IF sy-subrc = 0.
            ls_lg_ru_out-matnr = ls_lg_afpo-matnr.
          ENDIF.
          APPEND ls_lg_ru_out TO lt_lg_ru_out.
        ENDLOOP.
        SORT lt_lg_ru_out BY ersda erzet rueck rmzhl.

        IF is_paging-skip > 0.
          lv_lg_skip = is_paging-skip.
          DELETE lt_lg_ru_out TO lv_lg_skip.
        ENDIF.
        IF is_paging-top > 0.
          lv_lg_max = is_paging-top.
          DESCRIBE TABLE lt_lg_ru_out LINES lv_lg_zeile.
          IF lv_lg_zeile > lv_lg_max.
            lv_lg_max = lv_lg_max + 1.
            DELETE lt_lg_ru_out FROM lv_lg_max.
          ENDIF.
        ENDIF.
        copy_data_to_ref( EXPORTING is_data = lt_lg_ru_out CHANGING cr_data = er_entityset ).
    ENDCASE.
    RETURN.
  ENDIF.

*&---------------------------------------------------------------------*
*& DPC_EXT: Zc23Set, ZC23 (ZM_OFFENE_KDAUF) live mit Selektion fuer die Fiori-App ZC23
*& Klasse : ZCL_ZPOWERBI_EINKAUF_DPC_EXT
*& Methode: /IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET (redefiniert)
*& Stand  : 2026-10-15, saptasks/fiori_zc23
*&
*& EINFUEGEN direkt NACH dem Logistik-live-Block (LogTaSet/LogLiefSet/LogRueckSet)
*& und VOR "IF iv_entity_set_name <> 'FinanzJournalSet'."
*&
*& Die Logik bleibt in ZM_OFFENE_KDAUF: SUBMIT mit P_APP = X legt das Ergebnis nach dem
*& Materialanteil ins ABAP-Memory und endet ohne ALV und ohne Fortschreibung (P_UPDBI aus).
*&
*& SCHUTZ (Dienst ist auch die Power-BI-Quelle): Pflichtfilter Werk, Datvon, Datbis (EQ),
*& Zeitraum hoechstens 366 Tage, sonst Fehler ohne einen Reportlauf.
*& Filter (alle EQ): Werk, Datvon, Datbis (JJJJMMTT, Liefertermin VBEP-EDATU = S_MBDAT),
*& Kunnr, Matnr, Vbeln (je mehrfach moeglich; Dispo nicht: S_DISPO ist AFKO-DISPO, die Spalte DISPO ein anderer Schluessel), Mata (X/leer, Vorgabe X),
*& Mjung (X = juengste statt freigegebene Kalkulation), Mfrem (X = Fremdleistung zum Material),
*& Korr (V = korrigiert [Vorgabe], A = Absagegrund, L = alte Logik).
*&---------------------------------------------------------------------*

* Fiori-App ZC23, saptasks/fiori_zc23/ZC23_DPC_GET_ENTITYSET_ADD.abap

  IF iv_entity_set_name = 'Zc23Set'.

    DATA: lt_z23_out   TYPE STANDARD TABLE OF zstr_zc23_app,
          ls_z23_out   TYPE zstr_zc23_app,
          lt_z23_tab   TYPE STANDARD TABLE OF zmm_ueb_kdauf,
          ls_z23_tab   TYPE zmm_ueb_kdauf,
          lt_z23_sel   TYPE STANDARD TABLE OF rsparams,
          ls_z23_sel   TYPE rsparams,
          lv_z23_werk  TYPE werks_d,
          lv_z23_von   TYPE datum,
          lv_z23_bis   TYPE datum,
          lv_z23_mata  TYPE c LENGTH 1 VALUE 'X',
          lv_z23_mjung TYPE c LENGTH 1,
          lv_z23_mfrem TYPE c LENGTH 1,
          lv_z23_korr  TYPE c LENGTH 1 VALUE 'V',
          lv_z23_kunnr TYPE kunnr,
          lv_z23_matnr TYPE matnr,
          lv_z23_vbeln TYPE vbeln_va,
          lv_z23_tage  TYPE i,
          lv_z23_skip  TYPE i,
          lv_z23_max   TYPE i,
          lv_z23_zeile TYPE i,
          lv_z23_msg   TYPE bapi_msg.

    FIELD-SYMBOLS: <ls_z23_f> LIKE LINE OF it_filter_select_options,
                   <ls_z23_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_z23_f>.
      LOOP AT <ls_z23_f>-select_options ASSIGNING <ls_z23_o>
           WHERE sign = 'I' AND option = 'EQ'.
        CLEAR ls_z23_sel.
        ls_z23_sel-kind   = 'S'.
        ls_z23_sel-sign   = 'I'.
        ls_z23_sel-option = 'EQ'.
        CASE to_upper( <ls_z23_f>-property ).
          WHEN 'WERK'.
            lv_z23_werk = <ls_z23_o>-low.
          WHEN 'DATVON'.
            lv_z23_von = <ls_z23_o>-low.
          WHEN 'DATBIS'.
            lv_z23_bis = <ls_z23_o>-low.
          WHEN 'MATA'.
            lv_z23_mata = <ls_z23_o>-low.
          WHEN 'MJUNG'.
            lv_z23_mjung = <ls_z23_o>-low.
          WHEN 'MFREM'.
            lv_z23_mfrem = <ls_z23_o>-low.
          WHEN 'KORR'.
            lv_z23_korr = <ls_z23_o>-low.
          WHEN 'KUNNR'.
            CALL FUNCTION 'CONVERSION_EXIT_ALPHA_INPUT'
              EXPORTING input  = <ls_z23_o>-low
              IMPORTING output = lv_z23_kunnr.
            ls_z23_sel-selname = 'S_KUNDE'.
            ls_z23_sel-low     = lv_z23_kunnr.
            APPEND ls_z23_sel TO lt_z23_sel.
          WHEN 'MATNR'.
            CALL FUNCTION 'CONVERSION_EXIT_MATN1_INPUT'
              EXPORTING  input        = <ls_z23_o>-low
              IMPORTING  output       = lv_z23_matnr
              EXCEPTIONS length_error = 1
                         OTHERS       = 2.
            IF sy-subrc <> 0.
              lv_z23_matnr = <ls_z23_o>-low.
            ENDIF.
            ls_z23_sel-selname = 'S_MATNR'.
            ls_z23_sel-low     = lv_z23_matnr.
            APPEND ls_z23_sel TO lt_z23_sel.
          WHEN 'VBELN'.
            CALL FUNCTION 'CONVERSION_EXIT_ALPHA_INPUT'
              EXPORTING input  = <ls_z23_o>-low
              IMPORTING output = lv_z23_vbeln.
            ls_z23_sel-selname = 'S_KDAUF'.
            ls_z23_sel-low     = lv_z23_vbeln.
            APPEND ls_z23_sel TO lt_z23_sel.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Schutz: ohne Werk und Zeitraum kein Reportlauf
    lv_z23_tage = lv_z23_bis - lv_z23_von.
    IF lv_z23_werk IS INITIAL OR lv_z23_von IS INITIAL OR lv_z23_bis IS INITIAL
    OR lv_z23_tage < 0 OR lv_z23_tage > 366.
      lv_z23_msg = 'Zc23Set braucht Werk, Datvon und Datbis (JJJJMMTT), hoechstens 366 Tage.'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_z23_msg.
    ENDIF.

    CLEAR ls_z23_sel.
    ls_z23_sel-kind = 'P'.
    ls_z23_sel-selname = 'P_WERK'.  ls_z23_sel-low = lv_z23_werk.  APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_UPDBI'. ls_z23_sel-low = space.        APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_APP'.   ls_z23_sel-low = 'X'.          APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_MATA'.  ls_z23_sel-low = lv_z23_mata.  APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_MFREM'. ls_z23_sel-low = lv_z23_mfrem. APPEND ls_z23_sel TO lt_z23_sel.
*   Radiogruppen: genau ein X je Gruppe
    ls_z23_sel-selname = 'P_MFREI'. ls_z23_sel-low = COND #( WHEN lv_z23_mjung = 'X' THEN space ELSE 'X' ).
    APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_MJUNG'. ls_z23_sel-low = COND #( WHEN lv_z23_mjung = 'X' THEN 'X' ELSE space ).
    APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_KVOLL'. ls_z23_sel-low = COND #( WHEN lv_z23_korr = 'A' OR lv_z23_korr = 'L' THEN space ELSE 'X' ).
    APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_KABGR'. ls_z23_sel-low = COND #( WHEN lv_z23_korr = 'A' THEN 'X' ELSE space ).
    APPEND ls_z23_sel TO lt_z23_sel.
    ls_z23_sel-selname = 'P_KALT'.  ls_z23_sel-low = COND #( WHEN lv_z23_korr = 'L' THEN 'X' ELSE space ).
    APPEND ls_z23_sel TO lt_z23_sel.

    CLEAR ls_z23_sel.
    ls_z23_sel-kind    = 'S'.
    ls_z23_sel-selname = 'S_MBDAT'.
    ls_z23_sel-sign    = 'I'.
    ls_z23_sel-option  = 'BT'.
    ls_z23_sel-low     = lv_z23_von.
    ls_z23_sel-high    = lv_z23_bis.
    APPEND ls_z23_sel TO lt_z23_sel.

    FREE MEMORY ID 'ZM_OFFENE_KDAUF_APP'.
    SUBMIT zm_offene_kdauf WITH SELECTION-TABLE lt_z23_sel AND RETURN.
    IMPORT tab = lt_z23_tab FROM MEMORY ID 'ZM_OFFENE_KDAUF_APP'.
    FREE MEMORY ID 'ZM_OFFENE_KDAUF_APP'.

    LOOP AT lt_z23_tab INTO ls_z23_tab.
      CLEAR ls_z23_out.
      MOVE-CORRESPONDING ls_z23_tab TO ls_z23_out.
      CLEAR ls_z23_out-ernam.
      ls_z23_out-rownr  = sy-tabix.
      ls_z23_out-datvon = lv_z23_von.
      ls_z23_out-datbis = lv_z23_bis.
      ls_z23_out-mata   = lv_z23_mata.
      ls_z23_out-mjung  = lv_z23_mjung.
      ls_z23_out-mfrem  = lv_z23_mfrem.
      ls_z23_out-korr   = lv_z23_korr.
      APPEND ls_z23_out TO lt_z23_out.
    ENDLOOP.

    IF is_paging-skip > 0.
      lv_z23_skip = is_paging-skip.
      DELETE lt_z23_out TO lv_z23_skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_z23_max = is_paging-top + 1.
      DESCRIBE TABLE lt_z23_out LINES lv_z23_zeile.
      IF lv_z23_zeile >= lv_z23_max.
        DELETE lt_z23_out FROM lv_z23_max.
      ENDIF.
    ENDIF.

    copy_data_to_ref( EXPORTING is_data = lt_z23_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* ===== DPC_EXT GET_ENTITYSET: nach dem Zc23-Block, VOR "IF iv_entity_set_name <> 'FinanzJournalSet'." =====
* Shopfloor J5/J8/J11, docs/abap/ZSHOP_RM_ADD.abap

  IF iv_entity_set_name = 'ShopRmSet'.
    TYPES: BEGIN OF ty_rm_ru,
             aufnr TYPE afru-aufnr,
             aufpl TYPE afru-aufpl,
             vornr TYPE afru-vornr,
             arbid TYPE afru-arbid,
             ersda TYPE afru-ersda,
             lmnga TYPE afru-lmnga,
           END OF ty_rm_ru,
           BEGIN OF ty_rm_vg,
             aufpl TYPE afvc-aufpl,
             vornr TYPE afvc-vornr,
           END OF ty_rm_vg.
    DATA: lt_rm_out   TYPE STANDARD TABLE OF zstr_shop_rm,
          ls_rm_out   TYPE zstr_shop_rm,
          lt_rm_ru    TYPE STANDARD TABLE OF ty_rm_ru,
          ls_rm_ru    TYPE ty_rm_ru,
          lt_rm_vg    TYPE SORTED TABLE OF ty_rm_vg WITH UNIQUE KEY aufpl,
          ls_rm_vg    TYPE ty_rm_vg,
          lt_rm_afvc  TYPE STANDARD TABLE OF ty_rm_vg,
          lv_rm_werks TYPE werks_d,
          lv_rm_matnr TYPE matnr,
          lv_rm_zztyp TYPE mara-zztyp,
          lv_rm_arbpl TYPE arbpl,
          lv_rm_tag   TYPE d,
          lv_rm_alt   TYPE d,
          lv_rm_n     TYPE i,
          lv_rm_m     TYPE i,
          lv_rm_msg   TYPE bapi_msg,
          lr_rm_arbpl TYPE RANGE OF arbpl,
          ls_rm_arbpl LIKE LINE OF lr_rm_arbpl,
          lr_rm_arbid TYPE RANGE OF afru-arbid,
          ls_rm_arbid LIKE LINE OF lr_rm_arbid,
          lr_rm_ersda TYPE RANGE OF afru-ersda,
          ls_rm_ersda LIKE LINE OF lr_rm_ersda,
          lr_rm_typ   TYPE RANGE OF mara-zztyp,
          ls_rm_typ   LIKE LINE OF lr_rm_typ,
          lv_rm_typcd TYPE char10.
*   ZC27-Layout /NIN nachbilden: optionaler Materialausschluss Matex (PLAN_LAYOUTFILTER_2026-11-13)
    TYPES: BEGIN OF ty_rm_mat,
             aufnr TYPE afpo-aufnr,
             matnr TYPE afpo-matnr,
           END OF ty_rm_mat.
    DATA: lt_rm_mat   TYPE SORTED TABLE OF ty_rm_mat WITH UNIQUE KEY aufnr,
          ls_rm_mat   TYPE ty_rm_mat,
          lt_rm_teil  TYPE STANDARD TABLE OF string,
          lt_rm_mx    TYPE STANDARD TABLE OF string,
          lv_rm_mx    TYPE string,
          lv_rm_aus   TYPE abap_bool,
          lv_rm_matex TYPE char40.
    FIELD-SYMBOLS: <ls_rm_f> LIKE LINE OF it_filter_select_options,
                   <ls_rm_o> TYPE /iwbep/s_cod_select_option,
                   <ls_rm_a> TYPE zstr_shop_rm.

    LOOP AT it_filter_select_options ASSIGNING <ls_rm_f>.
      LOOP AT <ls_rm_f>-select_options ASSIGNING <ls_rm_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_rm_f>-property ).
          WHEN 'WERKS'. lv_rm_werks = <ls_rm_o>-low.
          WHEN 'ARBPL'.
            ls_rm_arbpl-sign = 'I'. ls_rm_arbpl-option = 'EQ'. ls_rm_arbpl-low = to_upper( <ls_rm_o>-low ).
            APPEND ls_rm_arbpl TO lr_rm_arbpl.
          WHEN 'ERSDA'.
            ls_rm_ersda-sign = 'I'. ls_rm_ersda-option = 'EQ'. ls_rm_ersda-low = <ls_rm_o>-low.
            APPEND ls_rm_ersda TO lr_rm_ersda.
          WHEN 'TYPCD'.
            lv_rm_typcd = <ls_rm_o>-low.
            ls_rm_typ-sign = 'I'. ls_rm_typ-low = <ls_rm_o>-low.
            IF <ls_rm_o>-low CA '*'.
              ls_rm_typ-option = 'CP'.
            ELSE.
              ls_rm_typ-option = 'EQ'.
            ENDIF.
            APPEND ls_rm_typ TO lr_rm_typ.
          WHEN 'MATEX'.
            lv_rm_matex = <ls_rm_o>-low.
            SPLIT <ls_rm_o>-low AT ',' INTO TABLE lt_rm_teil.
            LOOP AT lt_rm_teil INTO lv_rm_mx.
              CONDENSE lv_rm_mx.
              IF lv_rm_mx IS NOT INITIAL.
                APPEND lv_rm_mx TO lt_rm_mx.
              ENDIF.
            ENDLOOP.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Schutz: Pflichtfilter, hoechstens 30 Arbeitsplaetze und 7 Tage, nicht aelter als 400 Tage
    DESCRIBE TABLE lr_rm_arbpl LINES lv_rm_n.
    DESCRIBE TABLE lr_rm_ersda LINES lv_rm_m.
    lv_rm_alt = sy-datum - 400.
    LOOP AT lr_rm_ersda INTO ls_rm_ersda.
      lv_rm_tag = ls_rm_ersda-low.
      IF lv_rm_tag < lv_rm_alt OR lv_rm_tag > sy-datum.
        lv_rm_m = 0.
      ENDIF.
    ENDLOOP.
    IF lv_rm_werks IS INITIAL OR lv_rm_n < 1 OR lv_rm_n > 30 OR lv_rm_m < 1 OR lv_rm_m > 7.
      lv_rm_msg = 'ShopRmSet braucht Werks, Arbpl (1-30) und Ersda (JJJJMMTT, 1-7 Tage, max. 400 Tage zurueck).'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_rm_msg.
    ENDIF.

*   ZC27 BILDEN_RANGE
    SELECT objid FROM crhd INTO ls_rm_arbid-low
      WHERE werks = lv_rm_werks
        AND arbpl IN lr_rm_arbpl.
      ls_rm_arbid-sign = 'I'. ls_rm_arbid-option = 'EQ'.
      APPEND ls_rm_arbid TO lr_rm_arbid.
    ENDSELECT.

    IF lr_rm_arbid IS NOT INITIAL.
*     ZC27 LESEN_AFRU
      SELECT aufnr aufpl vornr arbid ersda lmnga FROM afru INTO TABLE lt_rm_ru
        WHERE ersda IN lr_rm_ersda
          AND werks = lv_rm_werks
          AND arbid IN lr_rm_arbid
          AND stokz = ' '
          AND stzhl = 0.

      LOOP AT lt_rm_ru INTO ls_rm_ru.
*       Typencode wie ZC27 (CHECK s_typcd), nur wenn gefiltert
        IF lr_rm_typ IS NOT INITIAL.
          CLEAR: lv_rm_matnr, lv_rm_zztyp.
          SELECT matnr INTO lv_rm_matnr FROM afpo UP TO 1 ROWS
            WHERE aufnr = ls_rm_ru-aufnr ORDER BY PRIMARY KEY.
          ENDSELECT.
          SELECT SINGLE zztyp FROM mara INTO lv_rm_zztyp WHERE matnr = lv_rm_matnr.
          CHECK lv_rm_zztyp IN lr_rm_typ.
        ENDIF.

*       Materialausschluss wie ZC27-Standardlayout /NIN (E CP); Material wie ZC27: erste AFPO-Position (ZPP_RM_MENGEN 85-91, 104)
        IF lt_rm_mx IS NOT INITIAL.
          READ TABLE lt_rm_mat INTO ls_rm_mat WITH TABLE KEY aufnr = ls_rm_ru-aufnr.
          IF sy-subrc <> 0.
            CLEAR ls_rm_mat.
            ls_rm_mat-aufnr = ls_rm_ru-aufnr.
            SELECT matnr INTO ls_rm_mat-matnr FROM afpo UP TO 1 ROWS
              WHERE aufnr = ls_rm_ru-aufnr ORDER BY PRIMARY KEY.
            ENDSELECT.
            INSERT ls_rm_mat INTO TABLE lt_rm_mat.
          ENDIF.
          lv_rm_aus = abap_false.
          LOOP AT lt_rm_mx INTO lv_rm_mx.
            IF ls_rm_mat-matnr CP lv_rm_mx.
              lv_rm_aus = abap_true.
              EXIT.
            ENDIF.
          ENDLOOP.
          CHECK lv_rm_aus = abap_false.
        ENDIF.

*       Hoechster Vorgang des Auftrags an den gewaehlten Arbeitsplaetzen (je Arbeitsplan einmal gelesen)
        READ TABLE lt_rm_vg INTO ls_rm_vg WITH TABLE KEY aufpl = ls_rm_ru-aufpl.
        IF sy-subrc <> 0.
          CLEAR lt_rm_afvc.
          SELECT aufpl vornr FROM afvc INTO TABLE lt_rm_afvc
            WHERE aufpl = ls_rm_ru-aufpl
              AND arbid IN lr_rm_arbid.
          SORT lt_rm_afvc BY vornr DESCENDING.
          CLEAR ls_rm_vg.
          READ TABLE lt_rm_afvc INTO ls_rm_vg INDEX 1.
          ls_rm_vg-aufpl = ls_rm_ru-aufpl.
          INSERT ls_rm_vg INTO TABLE lt_rm_vg.
        ENDIF.
        CHECK ls_rm_vg-vornr = ls_rm_ru-vornr.

        SELECT SINGLE arbpl FROM crhd INTO lv_rm_arbpl
          WHERE objty = 'A' AND objid = ls_rm_ru-arbid.
        READ TABLE lt_rm_out ASSIGNING <ls_rm_a>
          WITH KEY arbpl = lv_rm_arbpl ersda = ls_rm_ru-ersda.
        IF sy-subrc <> 0.
          CLEAR ls_rm_out.
          ls_rm_out-werks = lv_rm_werks.
          ls_rm_out-arbpl = lv_rm_arbpl.
          ls_rm_out-ersda = ls_rm_ru-ersda.
          ls_rm_out-typcd = lv_rm_typcd.
          ls_rm_out-matex = lv_rm_matex.
          APPEND ls_rm_out TO lt_rm_out ASSIGNING <ls_rm_a>.
        ENDIF.
        <ls_rm_a>-lmnga  = <ls_rm_a>-lmnga + round( val = ls_rm_ru-lmnga dec = 0 ).
        <ls_rm_a>-anzahl = <ls_rm_a>-anzahl + 1.
      ENDLOOP.
    ENDIF.

    SORT lt_rm_out BY ersda arbpl.
    copy_data_to_ref( EXPORTING is_data = lt_rm_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

  IF iv_entity_set_name = 'ShopProdSet'.
    TYPES: BEGIN OF ty_pd_fa,
             aufnr TYPE afko-aufnr,
             getri TYPE afko-getri,
             dispo TYPE afko-dispo,
             gamng TYPE afko-gamng,
             wemng TYPE afpo-wemng,
             posnr TYPE afpo-posnr,
           END OF ty_pd_fa.
    DATA: lt_pd_out   TYPE STANDARD TABLE OF zstr_shop_prod,
          ls_pd_out   TYPE zstr_shop_prod,
          lt_pd_fa    TYPE STANDARD TABLE OF ty_pd_fa,
          ls_pd_fa    TYPE ty_pd_fa,
          lv_pd_werks TYPE werks_d,
          lv_pd_tag   TYPE d,
          lv_pd_alt   TYPE d,
          lv_pd_m     TYPE i,
          lv_pd_last  TYPE afko-aufnr,
          lv_pd_msg   TYPE bapi_msg,
          lr_pd_dat   TYPE RANGE OF afko-getri,
          ls_pd_dat   LIKE LINE OF lr_pd_dat,
          lr_pd_disp  TYPE RANGE OF afko-dispo,
          ls_pd_disp  LIKE LINE OF lr_pd_disp.
    FIELD-SYMBOLS: <ls_pd_f> LIKE LINE OF it_filter_select_options,
                   <ls_pd_o> TYPE /iwbep/s_cod_select_option,
                   <ls_pd_a> TYPE zstr_shop_prod.

    LOOP AT it_filter_select_options ASSIGNING <ls_pd_f>.
      LOOP AT <ls_pd_f>-select_options ASSIGNING <ls_pd_o> WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_pd_f>-property ).
          WHEN 'WERKS'. lv_pd_werks = <ls_pd_o>-low.
          WHEN 'DATUM'.
            ls_pd_dat-sign = 'I'. ls_pd_dat-option = 'EQ'. ls_pd_dat-low = <ls_pd_o>-low.
            APPEND ls_pd_dat TO lr_pd_dat.
          WHEN 'DISPO'.
            ls_pd_disp-sign = 'I'. ls_pd_disp-low = to_upper( <ls_pd_o>-low ).
            IF <ls_pd_o>-low CA '*'.
              ls_pd_disp-option = 'CP'.
            ELSE.
              ls_pd_disp-option = 'EQ'.
            ENDIF.
            APPEND ls_pd_disp TO lr_pd_disp.
          WHEN OTHERS.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

    DESCRIBE TABLE lr_pd_dat LINES lv_pd_m.
    lv_pd_alt = sy-datum - 400.
    LOOP AT lr_pd_dat INTO ls_pd_dat.
      lv_pd_tag = ls_pd_dat-low.
      IF lv_pd_tag < lv_pd_alt OR lv_pd_tag > sy-datum.
        lv_pd_m = 0.
      ENDIF.
    ENDLOOP.
    IF lv_pd_werks IS INITIAL OR lv_pd_m < 1 OR lv_pd_m > 7.
      lv_pd_msg = 'ShopProdSet braucht Werks und Datum (Istendtermin JJJJMMTT, 1-7 Tage, max. 400 Tage zurueck).'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_pd_msg.
    ENDIF.

*   Fertigungsauftraege mit Istendtermin (AFKO-GETRI) im Datum, wie COOIS: Gesamtmenge AFKO-GAMNG je Auftrag
*   einmal, WE-Menge AFPO-WEMNG je Position
    SELECT k~aufnr k~getri k~dispo k~gamng p~wemng p~posnr
      FROM afko AS k INNER JOIN afpo AS p ON p~aufnr = k~aufnr
      INTO TABLE lt_pd_fa UP TO 50000 ROWS
      WHERE p~dwerk = lv_pd_werks
        AND k~getri IN lr_pd_dat
        AND k~dispo IN lr_pd_disp.
    SORT lt_pd_fa BY aufnr posnr.
    CLEAR lv_pd_last.
    LOOP AT lt_pd_fa INTO ls_pd_fa.
      READ TABLE lt_pd_out ASSIGNING <ls_pd_a>
        WITH KEY dispo = ls_pd_fa-dispo datum = ls_pd_fa-getri.
      IF sy-subrc <> 0.
        CLEAR ls_pd_out.
        ls_pd_out-werks = lv_pd_werks.
        ls_pd_out-dispo = ls_pd_fa-dispo.
        ls_pd_out-datum = ls_pd_fa-getri.
        APPEND ls_pd_out TO lt_pd_out ASSIGNING <ls_pd_a>.
      ENDIF.
      IF ls_pd_fa-aufnr <> lv_pd_last.
        <ls_pd_a>-gamng  = <ls_pd_a>-gamng + round( val = ls_pd_fa-gamng dec = 0 ).
        <ls_pd_a>-anzahl = <ls_pd_a>-anzahl + 1.
        lv_pd_last = ls_pd_fa-aufnr.
      ENDIF.
      <ls_pd_a>-wemng = <ls_pd_a>-wemng + round( val = ls_pd_fa-wemng dec = 0 ).
    ENDLOOP.

    SORT lt_pd_out BY datum dispo.
    copy_data_to_ref( EXPORTING is_data = lt_pd_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.
* ===== Ende DPC ========================================================

* ===== DPC_EXT GET_ENTITYSET: nach dem Zc23-Block, VOR "IF iv_entity_set_name <> 'FinanzJournalSet'." =====
* Einkauf Materialanteil Phase 2, docs/abap/ZZLO_TOPDOWN_ADD.abap

  IF iv_entity_set_name = 'ZloTopDownSet'.

    DATA: lt_zlo_out   TYPE STANDARD TABLE OF zstr_zlo_topdown,
          ls_zlo_out   TYPE zstr_zlo_topdown,
          lt_zlo_sel   TYPE STANDARD TABLE OF rsparams,
          ls_zlo_sel   TYPE rsparams,
          lt_zlo_dispo TYPE STANDARD TABLE OF dispo,
          lv_zlo_dispo TYPE dispo,
          lv_zlo_werk  TYPE werks_d,
          lv_zlo_matnr TYPE matnr,
          lv_zlo_anz   TYPE i,
          lv_zlo_skip  TYPE i,
          lv_zlo_max   TYPE i,
          lv_zlo_zeile TYPE i,
          lv_zlo_msg   TYPE bapi_msg.

    FIELD-SYMBOLS: <ls_zlo_f> LIKE LINE OF it_filter_select_options,
                   <ls_zlo_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_zlo_f>.
      LOOP AT <ls_zlo_f>-select_options ASSIGNING <ls_zlo_o>
           WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_zlo_f>-property ).
          WHEN 'WERKS'.
            lv_zlo_werk = <ls_zlo_o>-low.
          WHEN 'VKNR'.
            CALL FUNCTION 'CONVERSION_EXIT_MATN1_INPUT'
              EXPORTING  input        = <ls_zlo_o>-low
              IMPORTING  output       = lv_zlo_matnr
              EXCEPTIONS length_error = 1
                         OTHERS       = 2.
            IF sy-subrc <> 0.
              lv_zlo_matnr = <ls_zlo_o>-low.
            ENDIF.
            CLEAR ls_zlo_sel.
            ls_zlo_sel-kind    = 'S'.
            ls_zlo_sel-selname = 'S_MATNR'.
            ls_zlo_sel-sign    = 'I'.
            ls_zlo_sel-option  = 'EQ'.
            ls_zlo_sel-low     = lv_zlo_matnr.
            APPEND ls_zlo_sel TO lt_zlo_sel.
            lv_zlo_anz = lv_zlo_anz + 1.
          WHEN 'DISPO'.
            lv_zlo_dispo = <ls_zlo_o>-low.
            APPEND lv_zlo_dispo TO lt_zlo_dispo.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Schutz: ohne Werk 1100 und 1 bis 200 VKNR kein Reportlauf
    IF lv_zlo_werk <> '1100' OR lv_zlo_anz < 1 OR lv_zlo_anz > 200.
      lv_zlo_msg = 'ZloTopDownSet braucht Werks = 1100 und 1 bis 200 Vknr (EQ).'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_zlo_msg.
    ENDIF.

    CLEAR ls_zlo_sel.
    ls_zlo_sel-kind = 'P'.
    ls_zlo_sel-selname = 'P_TOPD'.  ls_zlo_sel-low = 'X'.   APPEND ls_zlo_sel TO lt_zlo_sel.
    ls_zlo_sel-selname = 'P_BOTU'.  ls_zlo_sel-low = space. APPEND ls_zlo_sel TO lt_zlo_sel.
    ls_zlo_sel-selname = 'P_APP'.   ls_zlo_sel-low = 'X'.   APPEND ls_zlo_sel TO lt_zlo_sel.
    ls_zlo_sel-selname = 'P_NOFRM'. ls_zlo_sel-low = 'X'.   APPEND ls_zlo_sel TO lt_zlo_sel.  " ZLO03 FIX 29

    FREE MEMORY ID 'ZZLO03_APP'.
    SUBMIT z_zlo03_turbo2 WITH SELECTION-TABLE lt_zlo_sel AND RETURN.
    IMPORT app_tab = lt_zlo_out FROM MEMORY ID 'ZZLO03_APP'.
    FREE MEMORY ID 'ZZLO03_APP'.

    LOOP AT lt_zlo_out INTO ls_zlo_out.
      lv_zlo_zeile = sy-tabix.
      IF lt_zlo_dispo IS NOT INITIAL.
        READ TABLE lt_zlo_dispo WITH KEY table_line = ls_zlo_out-dispo TRANSPORTING NO FIELDS.
        IF sy-subrc <> 0.
          DELETE lt_zlo_out INDEX lv_zlo_zeile.
          CONTINUE.
        ENDIF.
      ENDIF.
      ls_zlo_out-werks = lv_zlo_werk.
      MODIFY lt_zlo_out FROM ls_zlo_out INDEX lv_zlo_zeile TRANSPORTING werks.
    ENDLOOP.

    IF is_paging-skip > 0.
      lv_zlo_skip = is_paging-skip.
      DELETE lt_zlo_out TO lv_zlo_skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_zlo_max = is_paging-top + 1.
      DESCRIBE TABLE lt_zlo_out LINES lv_zlo_zeile.
      IF lv_zlo_zeile >= lv_zlo_max.
        DELETE lt_zlo_out FROM lv_zlo_max.
      ENDIF.
    ENDIF.

    copy_data_to_ref( EXPORTING is_data = lt_zlo_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.
* ===== Ende DPC ========================================================

* ===== DPC_EXT GET_ENTITYSET: nach dem ZloTopDownSet-Block, VOR "IF iv_entity_set_name <> 'FinanzJournalSet'." =====
* Monthly Review, offene Q1-Meldungen, saptasks/qm_meldungen/ZQM_MELDUNG_ADD.abap

  IF iv_entity_set_name = 'QmMeldungSet'.

    TYPES: BEGIN OF ty_qm_kopf,
             qmnum   TYPE qmel-qmnum,
             qmart   TYPE qmel-qmart,
             objnr   TYPE qmel-objnr,
             erdat   TYPE qmel-erdat,
             qmtxt   TYPE qmel-qmtxt,
             kunum   TYPE qmel-kunum,
             matnr   TYPE qmel-matnr,
             rkmng   TYPE qmel-rkmng,
             mgein   TYPE qmel-mgein,
             rkdat   TYPE qmel-rkdat,
             proddat TYPE qmel-proddat,
           END OF ty_qm_kopf.
    TYPES: BEGIN OF ty_qm_sm,
             qmnum TYPE qmsm-qmnum,
             erdat TYPE qmsm-erdat,
           END OF ty_qm_sm.
    TYPES: BEGIN OF ty_qm_pa,
             objnr   TYPE ihpa-objnr,
             counter TYPE ihpa-counter,
             parnr   TYPE ihpa-parnr,
           END OF ty_qm_pa.
    TYPES: BEGIN OF ty_qm_name,
             pernr TYPE pa0001-pernr,
             endda TYPE pa0001-endda,
             ename TYPE pa0001-ename,
           END OF ty_qm_name.
    TYPES: BEGIN OF ty_qm_ust,
             objnr TYPE jest-objnr,
             stat  TYPE jest-stat,
           END OF ty_qm_ust.
    TYPES: BEGIN OF ty_qm_jsto,
             objnr TYPE jsto-objnr,
             stsma TYPE jsto-stsma,
           END OF ty_qm_jsto.
    TYPES: BEGIN OF ty_qm_utxt,
             stsma TYPE tj30-stsma,
             estat TYPE tj30-estat,
             stonr TYPE tj30-stonr,
             txt30 TYPE tj30t-txt30,
           END OF ty_qm_utxt.
    TYPES: BEGIN OF ty_qm_kna1,
             kunnr TYPE kna1-kunnr,
             name1 TYPE kna1-name1,
           END OF ty_qm_kna1.
    TYPES: BEGIN OF ty_qm_makt,
             matnr TYPE makt-matnr,
             spras TYPE makt-spras,
             maktx TYPE makt-maktx,
           END OF ty_qm_makt.

    DATA: lt_qm_out   TYPE STANDARD TABLE OF zstr_qm_meldung,
          ls_qm_out   TYPE zstr_qm_meldung,
          lt_qm_kopf  TYPE STANDARD TABLE OF ty_qm_kopf,
          ls_qm_kopf  TYPE ty_qm_kopf,
          lt_qm_sm    TYPE STANDARD TABLE OF ty_qm_sm,
          ls_qm_sm    TYPE ty_qm_sm,
          lt_qm_pa    TYPE STANDARD TABLE OF ty_qm_pa,
          ls_qm_pa    TYPE ty_qm_pa,
          lt_qm_pernr TYPE STANDARD TABLE OF pa0001-pernr,
          lv_qm_pernr TYPE pa0001-pernr,
          lt_qm_name  TYPE STANDARD TABLE OF ty_qm_name,
          ls_qm_name  TYPE ty_qm_name,
          lt_qm_ust   TYPE STANDARD TABLE OF ty_qm_ust,
          ls_qm_ust   TYPE ty_qm_ust,
          lt_qm_jsto  TYPE STANDARD TABLE OF ty_qm_jsto,
          ls_qm_jsto  TYPE ty_qm_jsto,
          lt_qm_utxt  TYPE STANDARD TABLE OF ty_qm_utxt,
          ls_qm_utxt  TYPE ty_qm_utxt,
          lt_qm_kna1  TYPE STANDARD TABLE OF ty_qm_kna1,
          ls_qm_kna1  TYPE ty_qm_kna1,
          lt_qm_makt  TYPE STANDARD TABLE OF ty_qm_makt,
          ls_qm_makt  TYPE ty_qm_makt,
          lv_qm_line  TYPE bsvx-sttxt,
          lv_qm_unum  TYPE string,
          lv_qm_ualle TYPE string,
          lv_qm_skip  TYPE i,
          lv_qm_max   TYPE i,
          lv_qm_zeile TYPE i.

*   Offene Q1-Meldungen: nicht abgeschlossen (I0072), nicht zum Loeschen vorgemerkt (I0076)
    SELECT q~qmnum q~qmart q~objnr q~erdat q~qmtxt q~kunum q~matnr
           q~rkmng q~mgein q~rkdat q~proddat
      FROM qmel AS q
      INTO CORRESPONDING FIELDS OF TABLE lt_qm_kopf
      WHERE q~qmart    = 'Q1'
        AND q~kzloesch = ' '
        AND NOT EXISTS ( SELECT objnr FROM jest
                           WHERE objnr = q~objnr
                             AND stat  IN ('I0072','I0076')
                             AND inact = ' ' ).
    SORT lt_qm_kopf BY qmnum.

    IF lt_qm_kopf IS NOT INITIAL.
*     Erste Massnahme: kleinstes Anlagedatum der nicht geloeschten Massnahmen
      SELECT qmnum erdat FROM qmsm INTO TABLE lt_qm_sm
        FOR ALL ENTRIES IN lt_qm_kopf
        WHERE qmnum    = lt_qm_kopf-qmnum
          AND kzloesch = ' '.
      SORT lt_qm_sm BY qmnum erdat.
      DELETE ADJACENT DUPLICATES FROM lt_qm_sm COMPARING qmnum.

*     Bearbeiter: Partnerrolle VW (Verantwortlicher, TQ80-PARVW_VERA, Personalnummer)
      SELECT objnr counter parnr FROM ihpa INTO TABLE lt_qm_pa
        FOR ALL ENTRIES IN lt_qm_kopf
        WHERE objnr    = lt_qm_kopf-objnr
          AND parvw    = 'VW'
          AND kzloesch = ' '.
      SORT lt_qm_pa BY objnr counter.
      DELETE ADJACENT DUPLICATES FROM lt_qm_pa COMPARING objnr.
      LOOP AT lt_qm_pa INTO ls_qm_pa.
        lv_qm_pernr = ls_qm_pa-parnr.
        APPEND lv_qm_pernr TO lt_qm_pernr.
      ENDLOOP.
      SORT lt_qm_pernr.
      DELETE ADJACENT DUPLICATES FROM lt_qm_pernr.

*     Anwenderstatus (nur wenn der Meldung ein Statusschema zugeordnet ist)
      SELECT objnr stat FROM jest INTO TABLE lt_qm_ust
        FOR ALL ENTRIES IN lt_qm_kopf
        WHERE objnr = lt_qm_kopf-objnr
          AND stat  LIKE 'E%'
          AND inact = ' '.

      SELECT kunnr name1 FROM kna1 INTO TABLE lt_qm_kna1
        FOR ALL ENTRIES IN lt_qm_kopf
        WHERE kunnr = lt_qm_kopf-kunum.
      SORT lt_qm_kna1 BY kunnr.

      SELECT matnr spras maktx FROM makt INTO TABLE lt_qm_makt
        FOR ALL ENTRIES IN lt_qm_kopf
        WHERE matnr = lt_qm_kopf-matnr
          AND spras IN ('D','E').
      SORT lt_qm_makt BY matnr spras.
    ENDIF.

    IF lt_qm_pernr IS NOT INITIAL.
      SELECT pernr endda ename FROM pa0001 INTO TABLE lt_qm_name
        FOR ALL ENTRIES IN lt_qm_pernr
        WHERE pernr = lt_qm_pernr-table_line.
*     juengster Satz je Person (heute gueltig oder zuletzt gueltig)
      SORT lt_qm_name BY pernr ASCENDING endda DESCENDING.
      DELETE ADJACENT DUPLICATES FROM lt_qm_name COMPARING pernr.
    ENDIF.

    IF lt_qm_ust IS NOT INITIAL.
      SELECT objnr stsma FROM jsto INTO TABLE lt_qm_jsto
        FOR ALL ENTRIES IN lt_qm_ust
        WHERE objnr = lt_qm_ust-objnr.
      SORT lt_qm_jsto BY objnr.
      DELETE lt_qm_jsto WHERE stsma IS INITIAL.
    ENDIF.
    IF lt_qm_jsto IS NOT INITIAL.
      SELECT a~stsma a~estat a~stonr b~txt30
        FROM tj30 AS a INNER JOIN tj30t AS b
          ON  b~stsma = a~stsma
          AND b~estat = a~estat
        INTO TABLE lt_qm_utxt
        FOR ALL ENTRIES IN lt_qm_jsto
        WHERE a~stsma = lt_qm_jsto-stsma
          AND b~spras = 'D'.
      SORT lt_qm_utxt BY stsma estat.
    ENDIF.
    SORT lt_qm_ust BY objnr stat.

    LOOP AT lt_qm_kopf INTO ls_qm_kopf.
      CLEAR ls_qm_out.

      CALL FUNCTION 'CONVERSION_EXIT_ALPHA_OUTPUT'
        EXPORTING input  = ls_qm_kopf-qmnum
        IMPORTING output = ls_qm_out-qmnum.
      ls_qm_out-qmart = ls_qm_kopf-qmart.

*     Systemstatus-Kurztexte wie in IW53/QM03 (z. B. "MIAR FRDV OFMA"), Sprache DE
      CLEAR lv_qm_line.
      CALL FUNCTION 'STATUS_TEXT_EDIT'
        EXPORTING
          objnr            = ls_qm_kopf-objnr
          spras            = 'D'
          flg_user_stat    = ' '
          only_active      = 'X'
        IMPORTING
          line             = lv_qm_line
        EXCEPTIONS
          object_not_found = 1
          OTHERS           = 2.
      IF sy-subrc = 0.
        ls_qm_out-sysstat = lv_qm_line.
      ENDIF.

*     Anwenderstatus: Langtext (TXT30, DE); bevorzugt der Status mit Statusnummer
      CLEAR: lv_qm_unum, lv_qm_ualle.
      READ TABLE lt_qm_jsto INTO ls_qm_jsto WITH KEY objnr = ls_qm_kopf-objnr BINARY SEARCH.
      IF sy-subrc = 0.
        LOOP AT lt_qm_ust INTO ls_qm_ust WHERE objnr = ls_qm_kopf-objnr.
          READ TABLE lt_qm_utxt INTO ls_qm_utxt
               WITH KEY stsma = ls_qm_jsto-stsma estat = ls_qm_ust-stat BINARY SEARCH.
          IF sy-subrc <> 0.
            CONTINUE.
          ENDIF.
          IF ls_qm_utxt-stonr > 0.
            IF lv_qm_unum IS INITIAL.
              lv_qm_unum = ls_qm_utxt-txt30.
            ELSE.
              CONCATENATE lv_qm_unum ls_qm_utxt-txt30 INTO lv_qm_unum SEPARATED BY ' / '.
            ENDIF.
          ENDIF.
          IF lv_qm_ualle IS INITIAL.
            lv_qm_ualle = ls_qm_utxt-txt30.
          ELSE.
            CONCATENATE lv_qm_ualle ls_qm_utxt-txt30 INTO lv_qm_ualle SEPARATED BY ' / '.
          ENDIF.
        ENDLOOP.
      ENDIF.
      IF lv_qm_unum IS NOT INITIAL.
        ls_qm_out-status = lv_qm_unum.
      ELSE.
        ls_qm_out-status = lv_qm_ualle.
      ENDIF.

      IF ls_qm_kopf-kunum IS NOT INITIAL.
        CALL FUNCTION 'CONVERSION_EXIT_ALPHA_OUTPUT'
          EXPORTING input  = ls_qm_kopf-kunum
          IMPORTING output = ls_qm_out-kunnr.
        READ TABLE lt_qm_kna1 INTO ls_qm_kna1 WITH KEY kunnr = ls_qm_kopf-kunum BINARY SEARCH.
        IF sy-subrc = 0.
          ls_qm_out-kunde = ls_qm_kna1-name1.
        ENDIF.
      ENDIF.

      IF ls_qm_kopf-matnr IS NOT INITIAL.
        CALL FUNCTION 'CONVERSION_EXIT_MATN1_OUTPUT'
          EXPORTING  input  = ls_qm_kopf-matnr
          IMPORTING  output = ls_qm_out-matnr
          EXCEPTIONS OTHERS = 1.
        IF sy-subrc <> 0.
          ls_qm_out-matnr = ls_qm_kopf-matnr.
        ENDIF.
        READ TABLE lt_qm_makt INTO ls_qm_makt WITH KEY matnr = ls_qm_kopf-matnr spras = 'D' BINARY SEARCH.
        IF sy-subrc <> 0.
          READ TABLE lt_qm_makt INTO ls_qm_makt WITH KEY matnr = ls_qm_kopf-matnr spras = 'E' BINARY SEARCH.
        ENDIF.
        IF sy-subrc = 0.
          ls_qm_out-maktx = ls_qm_makt-maktx.
        ENDIF.
      ENDIF.

      ls_qm_out-menge = ls_qm_kopf-rkmng.
      IF ls_qm_kopf-mgein IS NOT INITIAL.
        CALL FUNCTION 'CONVERSION_EXIT_CUNIT_OUTPUT'
          EXPORTING
            input          = ls_qm_kopf-mgein
            language       = 'D'
          IMPORTING
            output         = ls_qm_out-mengeneinheit
          EXCEPTIONS
            unit_not_found = 1
            OTHERS         = 2.
        IF sy-subrc <> 0.
          ls_qm_out-mengeneinheit = ls_qm_kopf-mgein.
        ENDIF.
      ENDIF.

*     Fehlerbild = Kurztext der Meldung (QMEL-QMTXT)
      ls_qm_out-fehlerbild = ls_qm_kopf-qmtxt.

      IF ls_qm_kopf-erdat IS NOT INITIAL.
        ls_qm_out-angelegt = ls_qm_kopf-erdat.
      ENDIF.
      IF ls_qm_kopf-rkdat IS NOT INITIAL.
        ls_qm_out-ruecklieferung = ls_qm_kopf-rkdat.
      ENDIF.
      IF ls_qm_kopf-proddat IS NOT INITIAL.
        ls_qm_out-produktion = ls_qm_kopf-proddat.
      ENDIF.

      READ TABLE lt_qm_sm INTO ls_qm_sm WITH KEY qmnum = ls_qm_kopf-qmnum BINARY SEARCH.
      IF sy-subrc = 0 AND ls_qm_sm-erdat IS NOT INITIAL.
        ls_qm_out-massnahme = ls_qm_sm-erdat.
      ENDIF.

      READ TABLE lt_qm_pa INTO ls_qm_pa WITH KEY objnr = ls_qm_kopf-objnr BINARY SEARCH.
      IF sy-subrc = 0.
        lv_qm_pernr = ls_qm_pa-parnr.
        READ TABLE lt_qm_name INTO ls_qm_name WITH KEY pernr = lv_qm_pernr BINARY SEARCH.
        IF sy-subrc = 0.
          ls_qm_out-bearbeiter = ls_qm_name-ename.
        ENDIF.
      ENDIF.

*     Produktlinie: im System nicht eindeutig bestimmbar, bleibt leer (NOTES.md Abschnitt 3)
      APPEND ls_qm_out TO lt_qm_out.
    ENDLOOP.

    IF is_paging-skip > 0.
      lv_qm_skip = is_paging-skip.
      DELETE lt_qm_out TO lv_qm_skip.
    ENDIF.
    IF is_paging-top > 0.
      lv_qm_max = is_paging-top + 1.
      DESCRIBE TABLE lt_qm_out LINES lv_qm_zeile.
      IF lv_qm_zeile >= lv_qm_max.
        DELETE lt_qm_out FROM lv_qm_max.
      ENDIF.
    ENDIF.

    copy_data_to_ref( EXPORTING is_data = lt_qm_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.
* ===== Ende DPC ========================================================

* ===== DPC_EXT GET_ENTITYSET: nach dem QmMeldungSet-Block, VOR "IF iv_entity_set_name <> 'FinanzJournalSet'." =====
* Shopfloor Verkauf AE / Umsatz IST aus CE11000, saptasks/copa_verkauf/ZCOPA_SUM_ADD.abap

  IF iv_entity_set_name = 'CoPaSumSet'.

    TYPES: BEGIN OF ty_cp_sum,
             vrgar  TYPE ce11000-vrgar,
             wwpsp  TYPE ce11000-wwpsp,
             vv100  TYPE ce11000-vv100,
             vv110  TYPE ce11000-vv110,
             vv200  TYPE ce11000-vv200,
             vv210  TYPE ce11000-vv210,
             vv220  TYPE ce11000-vv220,
             vv230  TYPE ce11000-vv230,
             vv240  TYPE ce11000-vv240,
             vv250  TYPE ce11000-vv250,
             anzahl TYPE i,
           END OF ty_cp_sum.

    DATA: lt_cp_sum   TYPE STANDARD TABLE OF ty_cp_sum,
          ls_cp_sum   TYPE ty_cp_sum,
          lt_cp_out   TYPE STANDARD TABLE OF zstr_copa_sum,
          ls_cp_out   TYPE zstr_copa_sum,
          lv_cp_bukrs TYPE ce11000-bukrs,
          lv_cp_gjahr TYPE ce11000-gjahr,
          lv_cp_perde TYPE ce11000-perde,
          lv_cp_vrgar TYPE ce11000-vrgar,
          lv_cp_msg   TYPE bapi_msg.
    DATA: lr_cp_hzdat TYPE RANGE OF ce11000-hzdat,
          ls_cp_hzdat LIKE LINE OF lr_cp_hzdat,
          lv_cp_hzdat TYPE char8.

    FIELD-SYMBOLS: <ls_cp_f> LIKE LINE OF it_filter_select_options,
                   <ls_cp_o> TYPE /iwbep/s_cod_select_option.

    LOOP AT it_filter_select_options ASSIGNING <ls_cp_f>.
      LOOP AT <ls_cp_f>-select_options ASSIGNING <ls_cp_o>
           WHERE sign = 'I' AND option = 'EQ'.
        CASE to_upper( <ls_cp_f>-property ).
          WHEN 'BUKRS'.
            lv_cp_bukrs = <ls_cp_o>-low.
          WHEN 'GJAHR'.
            lv_cp_gjahr = <ls_cp_o>-low.
          WHEN 'PERDE'.
            lv_cp_perde = <ls_cp_o>-low.
          WHEN 'VRGAR'.
            lv_cp_vrgar = <ls_cp_o>-low.
        ENDCASE.
      ENDLOOP.
    ENDLOOP.

*   Optionaler Stichtag Hzdat (CE11000-HZDAT), jede Option (Cockpit: le); saptasks/copa_verkauf/ZCOPA_SUM_HZDAT_2026-11-13.abap
    LOOP AT it_filter_select_options ASSIGNING <ls_cp_f>.
      CHECK to_upper( <ls_cp_f>-property ) = 'HZDAT'.
      LOOP AT <ls_cp_f>-select_options ASSIGNING <ls_cp_o>.
        CLEAR ls_cp_hzdat.
        ls_cp_hzdat-sign   = <ls_cp_o>-sign.
        ls_cp_hzdat-option = <ls_cp_o>-option.
        ls_cp_hzdat-low    = <ls_cp_o>-low.
        ls_cp_hzdat-high   = <ls_cp_o>-high.
        APPEND ls_cp_hzdat TO lr_cp_hzdat.
        lv_cp_hzdat = <ls_cp_o>-low.
      ENDLOOP.
    ENDLOOP.

    IF lv_cp_bukrs IS INITIAL OR lv_cp_gjahr IS INITIAL OR lv_cp_perde IS INITIAL.
      lv_cp_msg = 'CoPaSumSet braucht Bukrs, Gjahr und Perde (z. B. 1100, 2026, 009).'.
      RAISE EXCEPTION TYPE /iwbep/cx_mgw_busi_exception
        EXPORTING
          textid  = /iwbep/cx_mgw_busi_exception=>business_error
          message = lv_cp_msg.
    ENDIF.

*   Waehrungstyp 01 (Buchungskreiswaehrung), nur Auftragseingang und Faktura
    IF lv_cp_vrgar IS INITIAL.
      SELECT vrgar wwpsp SUM( vv100 ) SUM( vv110 ) SUM( vv200 ) SUM( vv210 )
             SUM( vv220 ) SUM( vv230 ) SUM( vv240 ) SUM( vv250 ) COUNT( * )
        FROM ce11000
        INTO TABLE lt_cp_sum
        WHERE paledger = '01'
          AND bukrs    = lv_cp_bukrs
          AND gjahr    = lv_cp_gjahr
          AND perde    = lv_cp_perde
          AND hzdat    IN lr_cp_hzdat
          AND ( vrgar = 'A' OR vrgar = 'F' )
        GROUP BY vrgar wwpsp.
    ELSE.
      SELECT vrgar wwpsp SUM( vv100 ) SUM( vv110 ) SUM( vv200 ) SUM( vv210 )
             SUM( vv220 ) SUM( vv230 ) SUM( vv240 ) SUM( vv250 ) COUNT( * )
        FROM ce11000
        INTO TABLE lt_cp_sum
        WHERE paledger = '01'
          AND bukrs    = lv_cp_bukrs
          AND gjahr    = lv_cp_gjahr
          AND perde    = lv_cp_perde
          AND hzdat    IN lr_cp_hzdat
          AND vrgar    = lv_cp_vrgar
        GROUP BY vrgar wwpsp.
    ENDIF.

    LOOP AT lt_cp_sum INTO ls_cp_sum.
      CLEAR ls_cp_out.
      ls_cp_out-bukrs  = lv_cp_bukrs.
      ls_cp_out-gjahr  = lv_cp_gjahr.
      ls_cp_out-perde  = lv_cp_perde.
      ls_cp_out-vrgar  = ls_cp_sum-vrgar.
      ls_cp_out-wwpsp  = ls_cp_sum-wwpsp.
      ls_cp_out-netto  = ls_cp_sum-vv100 + ls_cp_sum-vv110 - ls_cp_sum-vv200 - ls_cp_sum-vv210
                       - ls_cp_sum-vv220 - ls_cp_sum-vv250 - ls_cp_sum-vv230 - ls_cp_sum-vv240.
      ls_cp_out-vv240  = ls_cp_sum-vv240.
      ls_cp_out-anzahl = ls_cp_sum-anzahl.
      ls_cp_out-hzdat  = lv_cp_hzdat.
      APPEND ls_cp_out TO lt_cp_out.
    ENDLOOP.

    SORT lt_cp_out BY vrgar wwpsp.
    copy_data_to_ref( EXPORTING is_data = lt_cp_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.
* ===== Ende DPC ========================================================

  IF iv_entity_set_name <> 'FinanzJournalSet'.
*   Jeder andere Aufruf geht unveraendert an die generierte Basisklasse.
    super->/iwbep/if_mgw_appl_srv_runtime~get_entityset(
      EXPORTING
        iv_entity_name           = iv_entity_name
        iv_entity_set_name       = iv_entity_set_name
        iv_source_name           = iv_source_name
        it_filter_select_options = it_filter_select_options
        it_order                 = it_order
        is_paging                = is_paging
        it_navigation_path       = it_navigation_path
        it_key_tab               = it_key_tab
        iv_filter_string         = iv_filter_string
        iv_search_string         = iv_search_string
        io_tech_request_context  = io_tech_request_context
      IMPORTING
        er_entityset             = er_entityset
        es_response_context      = es_response_context ).
    RETURN.
  ENDIF.

* ---------------------------------------------------------------------
* 1. Filter uebernehmen
* ---------------------------------------------------------------------
  LOOP AT it_filter_select_options ASSIGNING <ls_filter>.
    LOOP AT <ls_filter>-select_options ASSIGNING <ls_option>.

*     Je Zielbereich eine eigene Arbeitsstruktur. Eine gemeinsame waere
*     bequemer, wuerde aber beim APPEND in einen anders getypten Bereich
*     umsetzen: LOW von BUKRS ist vier Zeichen lang, LOW von BUDAT acht.
*     Ein Datumsfilter kaeme dabei abgeschnitten an und wuerde still
*     falsch selektieren.
      CASE to_upper( <ls_filter>-property ).
        WHEN 'BUKRS'.
          CLEAR ls_r_bukrs.
          ls_r_bukrs-sign   = <ls_option>-sign.
          ls_r_bukrs-option = <ls_option>-option.
          ls_r_bukrs-low    = <ls_option>-low.
          ls_r_bukrs-high   = <ls_option>-high.
          APPEND ls_r_bukrs TO lt_bukrs.
        WHEN 'GJAHR'.
          CLEAR ls_r_gjahr.
          ls_r_gjahr-sign   = <ls_option>-sign.
          ls_r_gjahr-option = <ls_option>-option.
          ls_r_gjahr-low    = <ls_option>-low.
          ls_r_gjahr-high   = <ls_option>-high.
          APPEND ls_r_gjahr TO lt_gjahr.
        WHEN 'BUDAT'.
*         Grenzen sammeln und danach zu EINEM Bereich zusammenfassen, statt
*         sie anzuhaengen: ein ABAP-Bereich ist ODER-verknuepft, "ab A ODER
*         vor B" waere der gesamte Bestand.
*
*         WICHTIG, gemessen am 2026-09-11: das rettet einen zweiseitigen
*         Datumsfilter NICHT. Bei zwei Bedingungen auf DEMSELBEN Feld
*         liefert das Gateway ueberhaupt keine Filteroptionen aus; hier
*         kommt dann gar nichts an, und der Filter faellt vollstaendig weg
*         (HTTP 500 nach 97 Sekunden, auch mit dieser Zusammenfassung).
*         Zwei Bedingungen auf VERSCHIEDENEN Feldern gehen dagegen in 1,5
*         Sekunden durch. Deshalb laedt der Leser ueber `Gjahr` und `Monat`,
*         also einen Filter je Feld. Der Code hier bleibt trotzdem richtig
*         und greift bei `EQ` und `BT` sowie bei einer einzelnen Grenze.
          CASE <ls_option>-option.
            WHEN 'GE'.
              lv_budat_lo = <ls_option>-low.
            WHEN 'GT'.
              lv_budat_lo = <ls_option>-low.
              lv_budat_lo = lv_budat_lo + 1.
            WHEN 'LE'.
              lv_budat_hi = <ls_option>-low.
            WHEN 'LT'.
              lv_budat_hi = <ls_option>-low.
              lv_budat_hi = lv_budat_hi - 1.
            WHEN 'EQ'.
              lv_budat_lo = <ls_option>-low.
              lv_budat_hi = <ls_option>-low.
            WHEN 'BT'.
              lv_budat_lo = <ls_option>-low.
              lv_budat_hi = <ls_option>-high.
            WHEN OTHERS.
*             Unbekannte Option unveraendert durchreichen, statt sie still
*             zu verschlucken.
              CLEAR ls_r_budat.
              ls_r_budat-sign   = <ls_option>-sign.
              ls_r_budat-option = <ls_option>-option.
              ls_r_budat-low    = <ls_option>-low.
              ls_r_budat-high   = <ls_option>-high.
              APPEND ls_r_budat TO lt_budat.
          ENDCASE.
        WHEN 'BLART'.
          CLEAR ls_r_blart.
          ls_r_blart-sign   = <ls_option>-sign.
          ls_r_blart-option = <ls_option>-option.
          ls_r_blart-low    = <ls_option>-low.
          ls_r_blart-high   = <ls_option>-high.
          APPEND ls_r_blart TO lt_blart.
        WHEN 'MONAT'.
*         Buchungsperiode. Darueber laedt der Leser monatsweise, weil zwei
*         Bedingungen auf demselben Feld nicht funktionieren, siehe unten.
          CLEAR ls_r_monat.
          ls_r_monat-sign   = <ls_option>-sign.
          ls_r_monat-option = <ls_option>-option.
          ls_r_monat-low    = <ls_option>-low.
          ls_r_monat-high   = <ls_option>-high.
          APPEND ls_r_monat TO lt_monat.
        WHEN OTHERS.  " bewusst ignoriert statt zu raten
      ENDCASE.
    ENDLOOP.
  ENDLOOP.

* Die gesammelten Datumsgrenzen zu genau einem Bereich zusammenfassen.
  IF lv_budat_lo IS NOT INITIAL OR lv_budat_hi IS NOT INITIAL.
    CLEAR ls_r_budat.
    ls_r_budat-sign = 'I'.
    IF lv_budat_lo IS NOT INITIAL AND lv_budat_hi IS NOT INITIAL.
      ls_r_budat-option = 'BT'.
      ls_r_budat-low    = lv_budat_lo.
      ls_r_budat-high   = lv_budat_hi.
    ELSEIF lv_budat_lo IS NOT INITIAL.
      ls_r_budat-option = 'GE'.
      ls_r_budat-low    = lv_budat_lo.
    ELSE.
      ls_r_budat-option = 'LE'.
      ls_r_budat-low    = lv_budat_hi.
    ENDIF.
    APPEND ls_r_budat TO lt_budat.
  ENDIF.

* ---------------------------------------------------------------------
* 2. Belegkoepfe. Belegart CO bleibt immer draussen, siehe Kopf.
* ---------------------------------------------------------------------
  TYPES: BEGIN OF ty_kopf,
           bukrs TYPE bkpf-bukrs,
           belnr TYPE bkpf-belnr,
           gjahr TYPE bkpf-gjahr,
           budat TYPE bkpf-budat,
           monat TYPE bkpf-monat,
           blart TYPE bkpf-blart,
           xblnr TYPE bkpf-xblnr,
           stblg TYPE bkpf-stblg,
           hwaer TYPE bkpf-hwaer,
           waers TYPE bkpf-waers,
         END OF ty_kopf.

  DATA: lt_kopf TYPE STANDARD TABLE OF ty_kopf,
        ls_kopf TYPE ty_kopf.

  SELECT bukrs belnr gjahr budat monat blart xblnr stblg hwaer waers
    FROM bkpf INTO TABLE lt_kopf
    WHERE bukrs IN lt_bukrs
      AND gjahr IN lt_gjahr
      AND monat IN lt_monat
      AND budat IN lt_budat
      AND blart IN lt_blart
      AND blart <> 'CO'.

  IF lt_kopf IS INITIAL.
    copy_data_to_ref( EXPORTING is_data = lt_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

  SORT lt_kopf BY bukrs belnr gjahr.

* ---------------------------------------------------------------------
* 3. Belegpositionen
* ---------------------------------------------------------------------
  TYPES: BEGIN OF ty_pos,
           bukrs TYPE bseg-bukrs,
           belnr TYPE bseg-belnr,
           gjahr TYPE bseg-gjahr,
           buzei TYPE bseg-buzei,
           hkont TYPE bseg-hkont,
           shkzg TYPE bseg-shkzg,
           dmbtr TYPE bseg-dmbtr,
           wrbtr TYPE bseg-wrbtr,
           kostl TYPE bseg-kostl,
           prctr TYPE bseg-prctr,
           sgtxt TYPE bseg-sgtxt,
           zfbdt TYPE bseg-zfbdt,
           zbd1t TYPE bseg-zbd1t,
           zbd2t TYPE bseg-zbd2t,
           zbd3t TYPE bseg-zbd3t,
           augdt TYPE bseg-augdt,
           augbl TYPE bseg-augbl,
         END OF ty_pos.

  DATA: lt_pos TYPE STANDARD TABLE OF ty_pos,
        ls_pos TYPE ty_pos.

  SELECT bukrs belnr gjahr buzei hkont shkzg dmbtr wrbtr
         kostl prctr sgtxt zfbdt zbd1t zbd2t zbd3t augdt augbl
    FROM bseg INTO TABLE lt_pos
    FOR ALL ENTRIES IN lt_kopf
    WHERE bukrs = lt_kopf-bukrs
      AND belnr = lt_kopf-belnr
      AND gjahr = lt_kopf-gjahr.

  IF lt_pos IS INITIAL.
    copy_data_to_ref( EXPORTING is_data = lt_out CHANGING cr_data = er_entityset ).
    RETURN.
  ENDIF.

* ---------------------------------------------------------------------
* 4. Kontotexte einmalig lesen, nicht je Position
* ---------------------------------------------------------------------
  DATA: lt_t001  TYPE STANDARD TABLE OF t001,
        ls_t001  TYPE t001,
        lv_ktopl TYPE t001-ktopl,
        lv_spras TYPE sy-langu.

  SELECT * FROM t001 INTO TABLE lt_t001
    FOR ALL ENTRIES IN lt_kopf
    WHERE bukrs = lt_kopf-bukrs.

* Die Sprache der Anmeldung ist bei einem OData-Aufruf NICHT zwangslaeufig
* Deutsch, und in SKAT stehen die Kontotexte hier ausschliesslich auf 'D'
* (gemessen am 2026-09-11: Konten 10230 und 30901 haben genau einen Satz,
* Sprache D). Die erste Fassung las nur mit sy-langu und lieferte deshalb
* durchgehend einen leeren Kontotext. Es werden nun beide Sprachen geladen und
* beim Lesen wird die Anmeldesprache bevorzugt, Deutsch ist der Rueckfall.
  lv_spras = sy-langu.
  IF lv_spras IS INITIAL.
    lv_spras = 'D'.
  ENDIF.

  TYPES: BEGIN OF ty_txt,
           ktopl TYPE skat-ktopl,
           saknr TYPE skat-saknr,
           spras TYPE skat-spras,
           txt50 TYPE skat-txt50,
         END OF ty_txt.

  DATA: lt_txt TYPE SORTED TABLE OF ty_txt
                WITH UNIQUE KEY ktopl saknr spras,
        ls_txt TYPE ty_txt.

  IF lt_t001 IS NOT INITIAL.
    SELECT ktopl saknr spras txt50 FROM skat
      INTO CORRESPONDING FIELDS OF TABLE lt_txt
      FOR ALL ENTRIES IN lt_t001
      WHERE ktopl = lt_t001-ktopl
        AND ( spras = lv_spras OR spras = 'D' ).
  ENDIF.

* ---------------------------------------------------------------------
* 5. Ausgabe zusammenstellen
* ---------------------------------------------------------------------
  LOOP AT lt_pos INTO ls_pos.

    READ TABLE lt_kopf INTO ls_kopf
      WITH KEY bukrs = ls_pos-bukrs
               belnr = ls_pos-belnr
               gjahr = ls_pos-gjahr
      BINARY SEARCH.
    IF sy-subrc <> 0.
      CONTINUE.
    ENDIF.

    CLEAR ls_out.
    ls_out-bukrs = ls_pos-bukrs.
    ls_out-belnr = ls_pos-belnr.
    ls_out-gjahr = ls_pos-gjahr.
    ls_out-buzei = ls_pos-buzei.
    ls_out-budat = ls_kopf-budat.
    ls_out-monat = ls_kopf-monat.
    ls_out-blart = ls_kopf-blart.
    ls_out-xblnr = ls_kopf-xblnr.
    ls_out-stblg = ls_kopf-stblg.
    ls_out-hwaer = ls_kopf-hwaer.

*   Transaktionswaehrung nur, wenn sie von der Hauswaehrung abweicht.
    IF ls_kopf-waers <> ls_kopf-hwaer.
      ls_out-waers = ls_kopf-waers.
    ENDIF.

    ls_out-hkont = ls_pos-hkont.
    ls_out-shkzg = ls_pos-shkzg.
    ls_out-dmbtr = ls_pos-dmbtr.
    ls_out-wrbtr = ls_pos-wrbtr.
    ls_out-kostl = ls_pos-kostl.
    ls_out-prctr = ls_pos-prctr.
    ls_out-sgtxt = ls_pos-sgtxt.
    ls_out-augdt = ls_pos-augdt.
    ls_out-augbl = ls_pos-augbl.

    CLEAR ls_txt.
    READ TABLE lt_t001 INTO ls_t001 WITH KEY bukrs = ls_pos-bukrs.
    IF sy-subrc = 0.
      lv_ktopl = ls_t001-ktopl.
*     Kein BINARY SEARCH: der Zusatz ist nur fuer Standardtabellen
*     erlaubt, lt_txt ist eine SORTED TABLE und sucht ohnehin binaer.
      READ TABLE lt_txt INTO ls_txt
        WITH KEY ktopl = lv_ktopl
                 saknr = ls_pos-hkont
                 spras = lv_spras.
      IF sy-subrc <> 0 AND lv_spras <> 'D'.
        READ TABLE lt_txt INTO ls_txt
          WITH KEY ktopl = lv_ktopl
                   saknr = ls_pos-hkont
                   spras = 'D'.
      ENDIF.
      IF sy-subrc = 0.
        ls_out-hkonttxt = ls_txt-txt50.
      ENDIF.
    ENDIF.

*   Nettofaelligkeit: FAEDT ist kein Tabellenfeld, sondern Basisdatum
*   plus Zahlungsziel. Ohne ZFBDT bleibt es leer; das betrifft rund vier
*   Fuenftel der Zeilen und ist richtig, weil Faelligkeit nur bei offenen
*   Posten eine Aussage hat.
    CLEAR ls_out-faedt.
    IF ls_pos-zfbdt IS NOT INITIAL.
      lv_tage = ls_pos-zbd1t.
      IF ls_pos-zbd2t > lv_tage.
        lv_tage = ls_pos-zbd2t.
      ENDIF.
      IF ls_pos-zbd3t > lv_tage.
        lv_tage = ls_pos-zbd3t.
      ENDIF.
      ls_out-faedt = ls_pos-zfbdt + lv_tage.
    ENDIF.

    APPEND ls_out TO lt_out.
  ENDLOOP.

  SORT lt_out BY bukrs gjahr belnr buzei.

* ---------------------------------------------------------------------
* 6. Paging. Der Leser blaettert in 1000er-Seiten.
* ---------------------------------------------------------------------
  IF is_paging-skip > 0.
    lv_skip = is_paging-skip.
    DELETE lt_out TO lv_skip.
  ENDIF.

  IF is_paging-top > 0.
    lv_max = is_paging-top.
    DESCRIBE TABLE lt_out LINES lv_zeile.
    IF lv_zeile > lv_max.
      lv_max = lv_max + 1.
      DELETE lt_out FROM lv_max.
    ENDIF.
  ENDIF.

  copy_data_to_ref( EXPORTING is_data = lt_out CHANGING cr_data = er_entityset ).

ENDMETHOD.
