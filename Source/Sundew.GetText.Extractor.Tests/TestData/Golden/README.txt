Golden PO files for sgx's PO writer.

w1 to w9 are the probes of the phase 5 spec (section 0, findings F1 to F8), run with Gettext.Tools 1.0.0 from the NuGet package folder
(msgmerge and msgcat report "GNU gettext-tools 1.0") with LC_ALL=C:

- w1: msgmerge t.pot into da.po (m1.po; m1-locale.po without LC_ALL=C, identical bytes), merged again (m2.po), msgcat of m1.po (c1.po).
- w2, w3, w7, w9: msgmerge of da.po with t.pot (m.po; w2 also m2.po, the second merge).
- w5: msgmerge of f.po with f.pot (fm.po).
- w6, w8: msgcat of the inputs: in.po to out.po, in2/in3 to out2/out3 (w6); bd/nw/fl/all to bdo/nwo/flo/allo, fz.po to fzo.po and
  msgmerge of fz.po with fz.pot to fzm.po (w8).
- w4: msgfmt inputs (a.po, b.po, c.po), not outputs.

outputs.txt lists the outputs; PoRoundTripTest reads each and writes it back byte for byte.
make.ps1 writes the outputs again (pwsh make.ps1 [-Gettext <folder>]) and records the version of msgmerge in version.txt; run it after
updating Gettext.Tools, then PoRoundTripTest.
The dates in the headers are the probes' own; files sgx writes in tests use a Saturday or Sunday.
