REPORT z_koi_zd05_vgl LINE-SIZE 255 NO STANDARD PAGE HEADING.
* $TMP-Test 2026-12-01 (Claude, Agent sap-t76), nur T76: ShopZd05Set gegen ZD05, je Disponent.
* Schreibt nichts in die Datenbank.
* Teil Report: die Formen read_material und check_unterdeckung von ZMM_CHECK_UMTERMINIERUNG (ZD05) per
*   externem PERFORM, Selektionswerte und Verbrauchszeitraum wie START-OF-SELECTION per ASSIGN gesetzt;
*   Ergebnis = globale Tabelle IT_MATNR des Reports (vor ALV, also ohne Layout).
* Teil Set: ZCL_ZPOWERBI_EINKAUF_DPC_EXT->GET_ENTITYSET wie das Gateway (Filter Werks, Dispo; ohne Paging).
* Vergleich je Material ueber alle Felder; Ausgabe als SALV-Liste (TYP, DISPO, MATNR, INFO).

INCLUDE <icon>.

DATA gv_dispo TYPE dispo.
PARAMETERS: p_werks TYPE werks_d DEFAULT '1100'.
SELECT-OPTIONS: s_dispo FOR gv_dispo DEFAULT '001' TO '006'.
PARAMETERS: p_alle AS CHECKBOX DEFAULT ' '.

TYPES: BEGIN OF ty_out,
         typ   TYPE c LENGTH 12,
         dispo TYPE c LENGTH 3,
         matnr TYPE c LENGTH 40,
         info  TYPE c LENGTH 200,
       END OF ty_out.
DATA: gt_out TYPE STANDARD TABLE OF ty_out,
      gs_out TYPE ty_out.

START-OF-SELECTION.
  DATA: lt_dispo TYPE STANDARD TABLE OF dispo,
        lv_dispo TYPE dispo.
  SELECT dispo FROM t024d INTO TABLE lt_dispo WHERE werks = p_werks AND dispo IN s_dispo.
  SORT lt_dispo.
  LOOP AT lt_dispo INTO lv_dispo.
    PERFORM vergleich USING lv_dispo.
  ENDLOOP.
  PERFORM anzeigen.

*---------------------------------------------------------------------*
FORM vergleich USING iv_dispo TYPE dispo.
  DATA: lt_rep    TYPE STANDARD TABLE OF zmm_check_umterm,
        ls_rep    TYPE zmm_check_umterm,
        lt_set    TYPE STANDARD TABLE OF zstr_shop_zd05,
        ls_set    TYPE zstr_shop_zd05,
        lr_dispo  TYPE RANGE OF marc-dispo,
        ls_rdispo LIKE LINE OF lr_dispo,
        lv_bis    TYPE d,
        lv_von    TYPE d,
        lo_dpc    TYPE REF TO zcl_zpowerbi_einkauf_dpc_ext,
        lt_filter TYPE /iwbep/t_mgw_select_option,
        ls_filter TYPE /iwbep/s_mgw_select_option,
        ls_so     TYPE /iwbep/s_cod_select_option,
        ls_paging TYPE /iwbep/s_mgw_paging,
        lr_data   TYPE REF TO data,
        lx        TYPE REF TO cx_root,
        lv_txt    TYPE string,
        lv_t0     TYPE i,
        lv_t1     TYPE i,
        lv_ms_rep TYPE i,
        lv_ms_set TYPE i,
        lv_tend   TYPE c LENGTH 1,
        lv_udek   TYPE c LENGTH 8,
        lv_nr     TYPE i,
        lv_ns     TYPE i,
        lv_nur_r  TYPE i,
        lv_nur_s  TYPE i,
        lv_anders TYPE i,
        lv_diff   TYPE string.
  FIELD-SYMBOLS: <werks> TYPE any,
                 <rs>    TYPE STANDARD TABLE,
                 <von>   TYPE any,
                 <bis>   TYPE any,
                 <it>    TYPE STANDARD TABLE,
                 <lt>    TYPE STANDARD TABLE.

* --- Report ZD05: Programm laden (Form mit leerem Werk liest keine Materialien), dann Globale setzen
  PERFORM read_material IN PROGRAM zmm_check_umterminierung IF FOUND.
  ASSIGN ('(ZMM_CHECK_UMTERMINIERUNG)P_WERKS') TO <werks>.
  IF sy-subrc <> 0. PERFORM zeile USING 'FEHLER' iv_dispo '' 'P_WERKS nicht erreichbar'. RETURN. ENDIF.
  ASSIGN ('(ZMM_CHECK_UMTERMINIERUNG)S_DISPO[]') TO <rs>.
  IF sy-subrc <> 0. PERFORM zeile USING 'FEHLER' iv_dispo '' 'S_DISPO nicht erreichbar'. RETURN. ENDIF.
  ASSIGN ('(ZMM_CHECK_UMTERMINIERUNG)W_DATUM_VON') TO <von>.
  IF sy-subrc <> 0. PERFORM zeile USING 'FEHLER' iv_dispo '' 'W_DATUM_VON nicht erreichbar'. RETURN. ENDIF.
  ASSIGN ('(ZMM_CHECK_UMTERMINIERUNG)W_DATUM_BIS') TO <bis>.
  IF sy-subrc <> 0. PERFORM zeile USING 'FEHLER' iv_dispo '' 'W_DATUM_BIS nicht erreichbar'. RETURN. ENDIF.
  ASSIGN ('(ZMM_CHECK_UMTERMINIERUNG)IT_MATNR') TO <it>.
  IF sy-subrc <> 0. PERFORM zeile USING 'FEHLER' iv_dispo '' 'IT_MATNR nicht erreichbar'. RETURN. ENDIF.

  GET RUN TIME FIELD lv_t0.
  <werks> = p_werks.
  ls_rdispo-sign = 'I'. ls_rdispo-option = 'EQ'. ls_rdispo-low = iv_dispo. APPEND ls_rdispo TO lr_dispo.
  <rs> = lr_dispo.
* wie START-OF-SELECTION (R 109-116)
  lv_bis = sy-datum.
  WHILE lv_bis+4(2) = sy-datum+4(2).
    lv_bis = lv_bis - 1.
  ENDWHILE.
  lv_von = lv_bis - 360.
  lv_von+6(2) = '01'.
  <bis> = lv_bis.
  <von> = lv_von.
  REFRESH <it>.
  PERFORM read_material IN PROGRAM zmm_check_umterminierung.
  PERFORM check_unterdeckung IN PROGRAM zmm_check_umterminierung.
  lt_rep = <it>.
  SORT lt_rep BY matnr.
  GET RUN TIME FIELD lv_t1.
  lv_ms_rep = ( lv_t1 - lv_t0 ) / 1000.

* --- Set wie das Gateway
  ls_so-sign = 'I'. ls_so-option = 'EQ'.
  ls_filter-property = 'Werks'. ls_so-low = p_werks. APPEND ls_so TO ls_filter-select_options. APPEND ls_filter TO lt_filter.
  CLEAR ls_filter. ls_filter-property = 'Dispo'. ls_so-low = iv_dispo. APPEND ls_so TO ls_filter-select_options.
  APPEND ls_filter TO lt_filter.
  CREATE OBJECT lo_dpc.
  GET RUN TIME FIELD lv_t0.
  TRY.
      lo_dpc->/iwbep/if_mgw_appl_srv_runtime~get_entityset(
        EXPORTING iv_entity_name = 'ShopZd05' iv_entity_set_name = 'ShopZd05Set' iv_source_name = 'ShopZd05'
                  it_filter_select_options = lt_filter is_paging = ls_paging
        IMPORTING er_entityset = lr_data ).
    CATCH cx_root INTO lx.
      lv_txt = lx->get_text( ).
      PERFORM zeile USING 'FEHLER' iv_dispo '' lv_txt.
      RETURN.
  ENDTRY.
  GET RUN TIME FIELD lv_t1.
  lv_ms_set = ( lv_t1 - lv_t0 ) / 1000.
  ASSIGN lr_data->* TO <lt>.
  lt_set = <lt>.
  SORT lt_set BY matnr.

* --- Vergleich
  lv_nr = lines( lt_rep ).
  lv_ns = lines( lt_set ).
  LOOP AT lt_rep INTO ls_rep.
    CASE ls_rep-zztendenz.
      WHEN icon_green_light.  lv_tend = 'G'.
      WHEN icon_red_light.    lv_tend = 'R'.
      WHEN icon_yellow_light. lv_tend = 'Y'.
      WHEN OTHERS.            lv_tend = '?'.
    ENDCASE.
    lv_udek = ls_rep-zzudek.
    IF p_alle = 'X'.
      lv_txt = |{ lv_udek } VBWBZ { ls_rep-zzvbwbz } OPT { ls_rep-zzsibe_opt } AKT { ls_rep-zzsibe_akt } ANT { ls_rep-zzantpl } T { lv_tend } { ls_rep-dismm } { ls_rep-zzlzcod } { ls_rep-maktx }|.
      PERFORM zeile USING 'REP' iv_dispo ls_rep-matnr lv_txt.
    ENDIF.
    READ TABLE lt_set INTO ls_set WITH KEY matnr = ls_rep-matnr BINARY SEARCH.
    IF sy-subrc <> 0.
      lv_nur_r = lv_nur_r + 1.
      lv_txt = |UD { lv_udek } nur im Report|.
      PERFORM zeile USING 'NUR_REPORT' iv_dispo ls_rep-matnr lv_txt.
      CONTINUE.
    ENDIF.
    CLEAR lv_diff.
    IF ls_set-udek <> lv_udek.            lv_diff = |{ lv_diff } UDEK { lv_udek }/{ ls_set-udek }|. ENDIF.
    IF ls_set-verbr_wbz <> ls_rep-zzvbwbz.  lv_diff = |{ lv_diff } VBWBZ { ls_rep-zzvbwbz }/{ ls_set-verbr_wbz }|. ENDIF.
    IF ls_set-sibe_opt <> ls_rep-zzsibe_opt. lv_diff = |{ lv_diff } OPT { ls_rep-zzsibe_opt }/{ ls_set-sibe_opt }|. ENDIF.
    IF ls_set-sibe_akt <> ls_rep-zzsibe_akt. lv_diff = |{ lv_diff } AKT { ls_rep-zzsibe_akt }/{ ls_set-sibe_akt }|. ENDIF.
    IF ls_set-ant_plan <> ls_rep-zzantpl.    lv_diff = |{ lv_diff } ANT { ls_rep-zzantpl }/{ ls_set-ant_plan }|. ENDIF.
    IF ls_set-tendenz <> lv_tend.            lv_diff = |{ lv_diff } TEND { lv_tend }/{ ls_set-tendenz }|. ENDIF.
    IF ls_set-dismm <> ls_rep-dismm.         lv_diff = |{ lv_diff } DISMM { ls_rep-dismm }/{ ls_set-dismm }|. ENDIF.
    IF ls_set-lzcode <> ls_rep-zzlzcod.      lv_diff = |{ lv_diff } LZ { ls_rep-zzlzcod }/{ ls_set-lzcode }|. ENDIF.
    IF ls_set-maktx <> ls_rep-maktx.         lv_diff = |{ lv_diff } MAKTX|. ENDIF.
    IF ls_set-werks <> p_werks OR ls_set-dispo <> iv_dispo. lv_diff = |{ lv_diff } WERKS/DISPO|. ENDIF.
    IF lv_diff IS NOT INITIAL.
      lv_anders = lv_anders + 1.
      PERFORM zeile USING 'ANDERS' iv_dispo ls_rep-matnr lv_diff.
    ENDIF.
  ENDLOOP.
  LOOP AT lt_set INTO ls_set.
    READ TABLE lt_rep TRANSPORTING NO FIELDS WITH KEY matnr = ls_set-matnr BINARY SEARCH.
    IF sy-subrc <> 0.
      lv_nur_s = lv_nur_s + 1.
      lv_txt = |UD { ls_set-udek } nur im Set|.
      PERFORM zeile USING 'NUR_SET' iv_dispo ls_set-matnr lv_txt.
    ENDIF.
  ENDLOOP.
  lv_txt = |Report { lv_nr } Set { lv_ns } nur_Report { lv_nur_r } nur_Set { lv_nur_s } anders { lv_anders } ms_Report { lv_ms_rep } ms_Set { lv_ms_set } von { lv_von } bis { lv_bis }|.
  PERFORM zeile USING 'SUMME' iv_dispo '' lv_txt.
ENDFORM.

*---------------------------------------------------------------------*
FORM zeile USING iv_typ iv_dispo iv_matnr iv_info.
  CLEAR gs_out.
  gs_out-typ = iv_typ. gs_out-dispo = iv_dispo. gs_out-matnr = iv_matnr. gs_out-info = iv_info.
  APPEND gs_out TO gt_out.
ENDFORM.

*---------------------------------------------------------------------*
FORM anzeigen.
  DATA: lo_alv TYPE REF TO cl_salv_table,
        lx     TYPE REF TO cx_root.
  TRY.
      cl_salv_table=>factory( IMPORTING r_salv_table = lo_alv CHANGING t_table = gt_out ).
      lo_alv->display( ).
    CATCH cx_root INTO lx.
      WRITE: / 'ALV Fehler'.
  ENDTRY.
ENDFORM.
