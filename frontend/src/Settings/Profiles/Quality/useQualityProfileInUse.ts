import { useMemo } from 'react';
import useRootFolders from 'RootFolder/useRootFolders';
import useSeries from 'Series/useSeries';
import { useImportListsData } from 'Settings/ImportLists/ImportLists/useImportLists';

function useQualityProfileInUse(id: number | undefined) {
  const { data: series = [] } = useSeries();
  const importLists = useImportListsData();
  const { data: rootFolders } = useRootFolders();

  return useMemo(() => {
    if (!id) {
      return {
        seriesCount: 0,
        importListCount: 0,
        rootFolderCount: 0,
      };
    }

    return {
      seriesCount: series.filter((s) => s.qualityProfileId === id).length,
      importListCount: importLists.filter(
        (list) => list.qualityProfileId === id
      ).length,
      rootFolderCount: rootFolders.filter(
        (folder) => folder.defaultQualityProfileId === id
      ).length,
    };
  }, [id, series, importLists, rootFolders]);
}

export default useQualityProfileInUse;
