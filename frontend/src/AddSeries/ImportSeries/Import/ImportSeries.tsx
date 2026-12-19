import React, { useEffect, useMemo, useRef } from 'react';
import { useParams } from 'react-router';
import {
  setAddSeriesOption,
  useAddSeriesOption,
} from 'AddSeries/addSeriesOptionsStore';
import { SelectProvider } from 'App/Select/SelectContext';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import { kinds } from 'Helpers/Props';
import useRootFolders, { useRootFolder } from 'RootFolder/useRootFolders';
import { useEditionProfilesData } from 'Settings/Profiles/Edition/useEditionProfiles';
import { useQualityProfilesData } from 'Settings/Profiles/Quality/useQualityProfiles';
import translate from 'Utilities/String/translate';
import ImportSeriesFooter from './ImportSeriesFooter';
import ImportSeriesList from './ImportSeriesList';
import { clearImportSeries } from './importSeriesStore';
import styles from './ImportSeries.module.css';

function ImportSeries() {
  const { rootFolderId: rootFolderIdString = '' } = useParams<{
    rootFolderId: string;
  }>();
  const rootFolderId = parseInt(rootFolderIdString);

  const {
    isFetching: rootFoldersFetching,
    isFetched: rootFoldersFetched,
    error: rootFoldersError,
    data: rootFolders,
  } = useRootFolders();

  const { data: rootFolderDetails } = useRootFolder(rootFolderId, false);

  const { path, unmappedFolders } = useMemo(() => {
    const rootFolder = rootFolders.find((r) => r.id === rootFolderId);

    return {
      path: rootFolder?.path ?? '',
      unmappedFolders: [
        ...(rootFolder?.unmappedFolders.map((unmappedFolder) => {
          return {
            ...unmappedFolder,
            id: unmappedFolder.name,
          };
        }) ?? []),
        ...(rootFolderDetails?.unsortedItems?.map((unsortedItem) => {
          return {
            ...unsortedItem,
            id: `unsorted:${unsortedItem.groupKey}`,
          };
        }) ?? []),
      ],
    };
  }, [rootFolders, rootFolderDetails, rootFolderId]);

  const qualityProfiles = useQualityProfilesData();

  const defaultQualityProfileId = useAddSeriesOption('qualityProfileId');

  const editionProfiles = useEditionProfilesData();

  const defaultEditionProfileId = useAddSeriesOption('editionProfileId');

  const scrollerRef = useRef<HTMLDivElement>(null);

  const items = useMemo(() => {
    return unmappedFolders;
  }, [unmappedFolders]);

  useEffect(() => {
    return () => {
      clearImportSeries();
    };
  }, [rootFolderId]);

  useEffect(() => {
    if (
      !defaultQualityProfileId ||
      !qualityProfiles.some((p) => p.id === defaultQualityProfileId)
    ) {
      setAddSeriesOption('qualityProfileId', qualityProfiles[0].id);
    }
  }, [defaultQualityProfileId, qualityProfiles]);

  useEffect(() => {
    if (
      editionProfiles.length &&
      !editionProfiles.some((p) => p.id === defaultEditionProfileId)
    ) {
      setAddSeriesOption(
        'editionProfileId',
        Math.min(...editionProfiles.map((p) => p.id))
      );
    }
  }, [defaultEditionProfileId, editionProfiles]);

  return (
    <SelectProvider items={items}>
      <PageContent title={translate('ImportSeries')}>
        <PageContentBody ref={scrollerRef}>
          <div className={styles.content}>
            <PageHeading
              scope={translate('Media')}
              title={translate('ImportSeries')}
            />

            {rootFoldersFetching && !rootFoldersFetched ? (
              <LoadingIndicator />
            ) : null}

            {!rootFoldersFetching && !!rootFoldersError ? (
              <Alert kind={kinds.DANGER}>
                {translate('RootFoldersLoadError')}
              </Alert>
            ) : null}

            {!rootFoldersError &&
            !rootFoldersFetching &&
            rootFoldersFetched &&
            !unmappedFolders.length ? (
              <Alert kind={kinds.INFO}>
                {translate('AllSeriesInRootFolderHaveBeenImported', { path })}
              </Alert>
            ) : null}

            {!rootFoldersError &&
            rootFoldersFetched &&
            !!unmappedFolders.length &&
            scrollerRef.current ? (
              <ImportSeriesList items={items} scrollerRef={scrollerRef} />
            ) : null}
          </div>
        </PageContentBody>

        {!rootFoldersError && rootFoldersFetched && !!unmappedFolders.length ? (
          <ImportSeriesFooter />
        ) : null}
      </PageContent>
    </SelectProvider>
  );
}

export default ImportSeries;
