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
        name={translate('Extra')}
        icon={icons.SPECIAL}
        kind={kinds.PINK}
        fullColorEvents={fullColorEvents}
        tooltip={translate('SpecialEpisode')}
      />
    );
  }

  if (showCutoffUnmetIcon) {
    iconsToShow.push(
      <LegendItem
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
          tooltip={translate('CalendarLegendEpisodeUnairedTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="unmonitored"
          tooltip={translate('CalendarLegendEpisodeUnmonitoredTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="missing"
          tooltip={translate('CalendarLegendEpisodeMissingTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="downloading"
          tooltip={translate('CalendarLegendEpisodeDownloadingTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="downloaded"
          tooltip={translate('CalendarLegendEpisodeDownloadedTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          name={translate('Premiere')}
          icon={icons.FIRST_CHAPTER}
          kind={kinds.INFO}
          fullColorEvents={fullColorEvents}
          tooltip={translate('CalendarLegendSeriesPremiereTooltip')}
        />

        {iconsToShow[0]}
      </div>

      {iconsToShow.length > 1 ? <div>{iconsToShow[1]}</div> : null}
    </div>
  );
}

export default Legend;
