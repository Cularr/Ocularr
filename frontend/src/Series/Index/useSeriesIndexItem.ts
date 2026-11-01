import { maxBy } from 'lodash';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import { Volume } from 'Series/Series';
import { useSingleSeries } from 'Series/useSeries';
import useSeriesQualityProfile from 'Series/useSeriesQualityProfile';

export function useSeriesIndexItem(seriesId: number) {
  const series = useSingleSeries(seriesId);
  const qualityProfile = useSeriesQualityProfile(series);

  const isRefreshingSeries = useCommandExecuting(CommandNames.RefreshSeries, {
    seriesIds: [seriesId],
  });

  const isSearchingSeries = useCommandExecuting(CommandNames.SeriesSearch, {
    seriesId,
  });

  const latestVolume: Volume | undefined = maxBy(
    series?.volumes || [],
    (volume) => volume.volumeNumber
  );

  return {
    series,
    qualityProfile,
    latestVolume,
    isRefreshingSeries,
    isSearchingSeries,
  };
}

export default useSeriesIndexItem;
