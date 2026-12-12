import React, { useCallback } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import CheckInput from 'Components/Form/CheckInput';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import styles from 'Organize/OrganizePreviewModalContent.module.css';
import { useSingleSeries } from 'Series/useSeries';
import { useMetadata } from 'Settings/Metadata/useMetadata';
import { CheckInputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import getSelectAllValue from 'Utilities/Table/getSelectAllValue';
import useVolumeTitle from 'Volume/useVolumeTitle';
import RetagPreviewRow from './RetagPreviewRow';
import useRetagPreview, {
  RetagPreviewFilter,
  RetagPreviewModel,
} from './useRetagPreview';

function getRelativePath(seriesPath: string, path: string) {
  const folder = seriesPath.replace(/[\\/]+$/, '');

  return path.startsWith(folder) && /[\\/]/.test(path.charAt(folder.length))
    ? path.slice(folder.length + 1)
    : path;
}

export interface RetagPreviewModalContentProps extends RetagPreviewFilter {
  seriesId: number;
  onModalClose: () => void;
}

function RetagPreviewModalContentInner({
  seriesId,
  volumeWorkId,
  volumeNumber,
  workFileId,
  onModalClose,
}: RetagPreviewModalContentProps) {
  const executeCommand = useExecuteCommand();
  const {
    items,
    isFetching: isPreviewFetching,
    isFetched,
    error,
  } = useRetagPreview(seriesId, {
    volumeWorkId,
    volumeNumber,
    workFileId,
  });
  const volumeTitle = useVolumeTitle(seriesId, volumeWorkId, volumeNumber);
  const series = useSingleSeries(seriesId)!;
  const { data: metadata, isFetched: isMetadataFetched } = useMetadata();
  const isTaggingEnabled = metadata.some(
    (item) => item.enable && item.implementation === 'ComicTagsMetadata'
  );
  const isFetching = isPreviewFetching && !isFetched;

  const { allSelected, allUnselected, getSelectedIds, selectAll, unselectAll } =
    useSelect<RetagPreviewModel>();

  const selectAllValue = getSelectAllValue(allSelected, allUnselected);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const handleRetagPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RetagFiles,
      files: getSelectedIds(),
      seriesId,
    });

    onModalClose();
  }, [seriesId, getSelectedIds, executeCommand, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {volumeWorkId == null && volumeNumber == null
          ? translate('RetagModalHeader')
          : translate('RetagModalHeaderVolume', { volume: volumeTitle })}
      </ModalHeader>

      <ModalBody>
        {isFetching ? <LoadingIndicator /> : null}

        {!isFetching && error ? (
          <Alert kind={kinds.DANGER}>{translate('RetagLoadError')}</Alert>
        ) : null}

        {!isFetching && isFetched && isMetadataFetched && !items.length ? (
          <div>
            {isTaggingEnabled
              ? translate('RetagNothingToRetag')
              : translate('RetagTaggingDisabled')}
          </div>
        ) : null}

        {!isFetching && isFetched && items.length ? (
          <div>
            <Alert>
              <InlineMarkdown
                data={translate('OrganizeRelativePaths', {
                  path: series.path,
                })}
                blockClassName={styles.path}
              />
            </Alert>

            <div className={styles.previews}>
              {items.map((item) => (
                <RetagPreviewRow
                  key={item.workFileId}
                  id={item.workFileId}
                  path={getRelativePath(series.path, item.path)}
                  changes={item.changes}
                />
              ))}
            </div>
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        {isFetched && items.length ? (
          <CheckInput
            className={styles.selectAllInput}
            containerClassName={styles.selectAllInputContainer}
            name="selectAll"
            ariaLabel={translate('SelectAll')}
            value={selectAllValue}
            onChange={handleSelectAllChange}
          />
        ) : null}

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.PRIMARY} onPress={handleRetagPress}>
          {translate('Retag')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

function RetagPreviewModalContent(props: RetagPreviewModalContentProps) {
  const { items } = useRetagPreview(props.seriesId, {
    volumeWorkId: props.volumeWorkId,
    volumeNumber: props.volumeNumber,
    workFileId: props.workFileId,
  });

  return (
    <SelectProvider<RetagPreviewModel> items={items}>
      <RetagPreviewModalContentInner {...props} />
    </SelectProvider>
  );
}

export default RetagPreviewModalContent;
