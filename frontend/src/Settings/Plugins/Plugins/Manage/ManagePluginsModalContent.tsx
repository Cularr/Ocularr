import React, { useCallback, useState } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Column from 'Components/Table/Column';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { kinds } from 'Helpers/Props';
import {
  setManagePluginsSort,
  useManagePluginsOptions,
} from 'Settings/Plugins/useManagePluginsOptionsStore';
import {
  PluginModel,
  useBulkDeletePlugins,
  useBulkEditPlugins,
  usePluginsData,
  useSortedPlugins,
} from 'Settings/Plugins/usePlugins';
import { CheckInputChanged } from 'typings/inputs';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import ManagePluginsEditModal from './Edit/ManagePluginsEditModal';
import ManagePluginsModalRow from './ManagePluginsModalRow';
import styles from './ManagePluginsModalContent.module.css';

const COLUMNS: Column[] = [
  {
    name: 'name',
    label: () => translate('Name'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'state',
    label: () => translate('Status'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'installedVersion',
    label: () => translate('Version'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'sourceName',
    label: () => translate('Source'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'autoUpdate',
    label: () => translate('PluginSettingsAutoUpdate'),
    isSortable: true,
    isVisible: true,
  },
];

interface ManagePluginsModalContentProps {
  onModalClose(): void;
}

function ManagePluginsModalContentInner(props: ManagePluginsModalContentProps) {
  const { onModalClose } = props;

  const { sortKey, sortDirection } = useManagePluginsOptions();
  const { data, isFetching, isFetched, error } = useSortedPlugins(
    sortKey,
    sortDirection
  );

  const { isDeleting, bulkDeletePlugins } = useBulkDeletePlugins();
  const { isSaving, bulkEditPlugins } = useBulkEditPlugins();

  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);

  const {
    allSelected,
    allUnselected,
    anySelected,
    getSelectedIds,
    selectAll,
    unselectAll,
    useSelectedIds,
  } = useSelect<PluginModel>();

  const onSortPress = useCallback((value: string) => {
    setManagePluginsSort({ sortKey: value });
  }, []);

  const onDeletePress = useCallback(() => {
    setIsDeleteModalOpen(true);
  }, [setIsDeleteModalOpen]);

  const onDeleteModalClose = useCallback(() => {
    setIsDeleteModalOpen(false);
  }, [setIsDeleteModalOpen]);

  const onEditPress = useCallback(() => {
    setIsEditModalOpen(true);
  }, [setIsEditModalOpen]);

  const onEditModalClose = useCallback(() => {
    setIsEditModalOpen(false);
  }, [setIsEditModalOpen]);

  const onConfirmDelete = useCallback(() => {
    bulkDeletePlugins({ ids: getSelectedIds() });
    setIsDeleteModalOpen(false);
  }, [bulkDeletePlugins, getSelectedIds]);

  const onSavePress = useCallback(
    (payload: object) => {
      setIsEditModalOpen(false);

      bulkEditPlugins({
        ids: getSelectedIds(),
        ...payload,
      });
    },
    [getSelectedIds, bulkEditPlugins]
  );

  const onSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const selectedIds = useSelectedIds();
  const errorMessage = getErrorMessage(error, translate('PluginsLoadError'));

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('ManagePlugins')}</ModalHeader>
      <ModalBody>
        {isFetching ? <LoadingIndicator /> : null}

        {error ? <div>{errorMessage}</div> : null}

        {isFetched && !error && !data.length ? (
          <p className={styles.filteredMessage}>
            {translate('NoPluginsFound')}
          </p>
        ) : null}

        {isFetched && !!data.length && !isFetching ? (
          <Table
            columns={COLUMNS}
            horizontalScroll={true}
            selectAll={true}
            allSelected={allSelected}
            allUnselected={allUnselected}
            sortKey={sortKey}
            sortDirection={sortDirection}
            onSelectAllChange={onSelectAllChange}
            onSortPress={onSortPress}
          >
            <TableBody>
              {data.map((item) => {
                return (
                  <ManagePluginsModalRow
                    key={item.id}
                    {...item}
                    columns={COLUMNS}
                  />
                );
              })}
            </TableBody>
          </Table>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <div className={styles.leftButtons}>
          <SpinnerButton
            kind={kinds.DANGER}
            isSpinning={isDeleting}
            isDisabled={!anySelected}
            onPress={onDeletePress}
          >
            {translate('Delete')}
          </SpinnerButton>

          <SpinnerButton
            isSpinning={isSaving}
            isDisabled={!anySelected}
            onPress={onEditPress}
          >
            {translate('Edit')}
          </SpinnerButton>
        </div>

        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>

      <ManagePluginsEditModal
        isOpen={isEditModalOpen}
        pluginIds={selectedIds}
        onModalClose={onEditModalClose}
        onSavePress={onSavePress}
      />

      <ConfirmModal
        isOpen={isDeleteModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteSelectedPlugins')}
        message={translate('DeleteSelectedPluginsMessageText', {
          count: selectedIds.length,
        })}
        confirmLabel={translate('Delete')}
        onConfirm={onConfirmDelete}
        onCancel={onDeleteModalClose}
      />
    </ModalContent>
  );
}

function ManagePluginsModalContent(props: ManagePluginsModalContentProps) {
  const items = usePluginsData();

  return (
    <SelectProvider items={items}>
      <ManagePluginsModalContentInner {...props} />
    </SelectProvider>
  );
}

export default ManagePluginsModalContent;
