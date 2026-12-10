import React from 'react';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import LegendItem from './LegendItem';
import styles from './Legend.module.css';

function Legend() {
  const { showSpecialIcon, showCutoffUnmetIcon, fullColorEvents } =
    useCalendarOptions();

  const iconsToShow = [];

  if (showSpecialIcon) {
    iconsToShow.push(
      <LegendItem
        key="extra"
        name={translate('Extra')}
        icon={icons.SPECIAL}
        kind={kinds.PINK}
        fullColorEvents={fullColorEvents}
        tooltip={translate('ExtraWork')}
      />
    );
  }

  if (showCutoffUnmetIcon) {
    iconsToShow.push(
      <LegendItem
        key="cutoffNotMet"
        name={translate('CutoffNotMet')}
        icon={icons.CUTOFF_NOT_MET}
        kind={kinds.WARNING}
        fullColorEvents={fullColorEvents}
        tooltip={translate('QualityCutoffNotMet')}
      />
    );
  }

  return (
    <div className={styles.legend}>
      <div>
        <LegendItem
          status="unreleased"
          tooltip={translate('CalendarLegendWorkUnreleasedTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="unmonitored"
          tooltip={translate('CalendarLegendWorkUnmonitoredTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="missing"
          tooltip={translate('CalendarLegendWorkMissingTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="downloading"
          tooltip={translate('CalendarLegendWorkDownloadingTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="downloaded"
          tooltip={translate('CalendarLegendWorkDownloadedTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          name={translate('FirstWork')}
          icon={icons.FIRST_CHAPTER}
          kind={kinds.INFO}
          fullColorEvents={fullColorEvents}
          tooltip={translate('CalendarLegendFirstWorkTooltip')}
        />

        <LegendItem
          name={translate('Hidden')}
          icon={icons.EDITIONS}
          fullColorEvents={fullColorEvents}
          tooltip={translate('SeriesIndexFooterHiddenEditions')}
        />
      </div>

      {iconsToShow.length ? <div>{iconsToShow}</div> : null}
    </div>
  );
}

export default Legend;
